using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Carro, moto e caminhão: o próprio jogo dirige até o waypoint do mapa, ou
    /// fica passeando pela cidade se não houver waypoint. Perto do waypoint,
    /// procura uma vaga na beira da rua e encosta lá, do mesmo jeito que entra
    /// devagar num marcador de missão. Sem vaga, para onde a tarefa do jogo parar.
    /// </summary>
    internal sealed class PilotoDeCarro : JeitoDeVeiculo
    {
        /// <summary>A tarefa do jogo para a uns 20 m antes do destino.</summary>
        private const float DistanciaDeParadaDaTarefa = 20f;

        /// <summary>Perto assim do destino e quase parado, conta como chegada.</summary>
        private const float RaioDeChegada = 30f;

        private const int TempoParadoAteReplanejarMs = 8000;

        // Marcador de missão tem que ser pisado: perto em linha reta pode ser do outro lado de um muro.
        private const float ParadaNoMarcador = 2f;
        private const float RaioNoMarcador = 4f;
        private const int ParadoNoMarcadorMs = 4000;
        private const float VelocidadeNoMarcadorMs = 7f;
        private const int TentativasNoMarcador = 3;

        /// <summary>A esta distância do waypoint, em metros, começa a procurar vaga. A busca olha até uns 90 m à frente.</summary>
        private const float DistanciaPraProcurarVaga = 70f;

        /// <summary>Vaga mais longe que isso do waypoint, em metros, deixaria o jogador longe demais do destino.</summary>
        private const float VagaLongeDoWaypoint = 40f;

        // Vaga mais perto que a freada não serve: o carro passaria dela. Freada calma (m/s²) e folga (m).
        private const float FreadaAteAVaga = 4f;
        private const float FolgaAteAVaga = 10f;

        private readonly EstiloDoPiloto _estilo;
        private readonly Func<bool> _destinoEhMarcador;
        private readonly RotaDeCarro _rota;
        private readonly RotaDeCarro _rotaFinal = new RotaDeCarro(
            ParadaNoMarcador, RaioNoMarcador, ParadoNoMarcadorMs, EstilosDoPiloto.Manobrando);
        private readonly Tentativas _tentativas = new Tentativas(TentativasNoMarcador);
        private Vector3? _destino;
        private bool _ateOMarcador;
        private bool _encostando;

        /// <summary>A vaga na beira perto do waypoint, quando o carro já está indo pra ela.</summary>
        private VagaNaRua _vaga;

        /// <param name="destinoEhMarcador">Se o destino de agora é um marcador do mapa, e não um waypoint solto.</param>
        public PilotoDeCarro(EstiloDoPiloto estilo, Func<bool> destinoEhMarcador)
            : base(minimaKmh: 10, inicialKmh: EstilosDoPiloto.VelocidadeInicialKmh(estilo), maximaKmh: 200)
        {
            _estilo = estilo;
            _destinoEhMarcador = destinoEhMarcador;
            _rota = new RotaDeCarro(DistanciaDeParadaDaTarefa, RaioDeChegada, TempoParadoAteReplanejarMs,
                EstilosDoPiloto.Bandeiras(estilo));
        }

        protected override string AvisoDeQuebra => Texto.De("O carro quebrou.");

        public override bool Serve(Vehicle veiculo) => veiculo != null && Veiculos.EhDeRua(veiculo)
            && Configuracao.Atual.Direcao.EstiloDoPiloto == _estilo;

        public override void Partir(Vector3? destino)
        {
            _rotaFinal.Preparar(Jogador, Veiculo);
            _rota.Preparar(Jogador, Veiculo);
            if (EstilosDoPiloto.DirigeComoPiloto(_estilo))
                RotaDeCarro.PrepararPiloto(Jogador);
            _rota.MudarEstilo(EstilosDoPiloto.Bandeiras(_estilo)
                | EstilosDoPiloto.OpcoesDeCaminho(Configuracao.Atual.Direcao));

            if (destino == null)
            {
                Passear();
                Fala.Pedir(Texto.De("Piloto automático passeando a {0} quilômetros por hora. Marque um waypoint pra ir a um lugar.",
                    VelocidadeKmh));
                return;
            }

            IrPara(destino.Value);
            string distancia = TextoDeDistancia.MetrosOuQuilometros(
                Geometria.Distancia2D(Jogador.Position, destino.Value));
            Fala.Pedir(_estilo == EstiloDoPiloto.Corrida
                ? Texto.De("Piloto em corrida pro waypoint a {0} quilômetros por hora. {1}.", VelocidadeKmh, distancia)
                : Texto.De("Piloto automático indo pro waypoint a {0} quilômetros por hora. {1}.", VelocidadeKmh, distancia));
        }

        public override void IrPara(Vector3 destino)
        {
            _destino = destino;
            _ateOMarcador = _destinoEhMarcador();
            _encostando = false;
            _vaga = null;
            _rota.IrPara(destino, VelocidadeMs);
        }

        public override FimDoPiloto Conferir()
        {
            if (_destino == null)
                return null;
            if (_encostando)
                return _vaga != null ? ConferirVaga() : ConferirMarcador();
            if (_ateOMarcador && _rota.DistanciaQueFalta <= RaioDeChegada)
            {
                EncostarNoMarcador();
                return null;
            }
            if (!_ateOMarcador && _rota.DistanciaQueFalta <= DistanciaPraProcurarVaga && TentarEncostarNaBeira())
                return null;

            switch (_rota.Conferir())
            {
                case AndamentoDaRota.Chegou:
                    return new FimDoPiloto(Texto.De("Chegou ao destino. Você está no controle."));
                case AndamentoDaRota.Refeita:
                    Fala.Pedir(Texto.De("Recalculando a rota."));
                    Log.Info("Piloto parado há muito tempo. Tarefa refeita a "
                        + _rota.DistanciaQueFalta.ToString("F0") + " m do destino.");
                    return null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// O jeito agressivo fica gravado no jogador: sem desfazer, a próxima tarefa
        /// de dirigir dada a ele (outro piloto, uma missão) sairia agressiva.
        /// </summary>
        public override void Encerrar()
        {
            if (EstilosDoPiloto.DirigeComoPiloto(_estilo) && Jogador != null && Jogador.Exists())
                RotaDeCarro.PrepararMotorista(Jogador);
        }

        /// <summary>Encostar é devagar e com cuidado, qualquer que seja o estilo da viagem.</summary>
        private void ComecarAEncostar()
        {
            _encostando = true;
            RotaDeCarro.PrepararMotorista(Jogador);
        }

        private void EncostarNoMarcador()
        {
            ComecarAEncostar();
            _tentativas.Reiniciar(Veiculo.Position);
            _rotaFinal.IrPara(_destino.Value, Math.Min(VelocidadeMs, VelocidadeNoMarcadorMs));
            Log.Info("Piloto: entrando no marcador, a " + _rota.DistanciaQueFalta.ToString("F0") + " m.");
        }

        /// <summary>Achou vaga perto do waypoint: leva o carro devagar até ela, como no marcador.</summary>
        private bool TentarEncostarNaBeira()
        {
            VagaNaRua vaga = BuscaDeVaga.ProcurarPerto(Veiculo, _destino.Value, VagaLongeDoWaypoint);
            float freada = Veiculo.Speed * Veiculo.Speed / (2f * FreadaAteAVaga) + FolgaAteAVaga;
            if (vaga == null || Geometria.Distancia2D(Veiculo.Position, vaga.Ponto) < freada)
                return false;

            _vaga = vaga;
            ComecarAEncostar();
            _tentativas.Reiniciar(Veiculo.Position);
            _rotaFinal.IrPara(vaga.Ponto, Math.Min(VelocidadeMs, VelocidadeNoMarcadorMs));
            Fala.Pedir(Texto.De("Chegando. Vou encostar na beira da rua."));
            Log.Info("Piloto: encostando perto do waypoint, vaga a "
                + Geometria.Distancia2D(vaga.Ponto, _destino.Value).ToString("F0") + " m dele.");
            return true;
        }

        private FimDoPiloto ConferirVaga()
        {
            switch (_rotaFinal.Conferir())
            {
                case AndamentoDaRota.Chegou:
                    return new FimDoPiloto(_vaga.DescreverParada(Veiculo) + " "
                        + Texto.De("Waypoint a {0}. Você está no controle.", TextoDePosicao.NoChaoAte(_destino.Value)));
                case AndamentoDaRota.Refeita:
                    return _tentativas.PodeTentar(Veiculo.Position)
                        ? null
                        : new FimDoPiloto(Texto.De("Não consegui encostar. O waypoint está a {0}. Você está no controle.",
                            AteLa(_destino.Value)));
                default:
                    return null;
            }
        }

        private FimDoPiloto ConferirMarcador()
        {
            switch (_rotaFinal.Conferir())
            {
                case AndamentoDaRota.Chegou:
                    return new FimDoPiloto(Texto.De("Chegou ao marcador. Você está no controle."));
                case AndamentoDaRota.Refeita:
                    // Dentro de um prédio não adianta insistir com o carro. Em missão pode ser uma garagem.
                    bool insistir = Game.IsMissionActive || !Corpo.EhInterior(_destino.Value);
                    return insistir && _tentativas.PodeTentar(Veiculo.Position) ? null : NaoPassaDaqui();
                default:
                    return null;
            }
        }

        private FimDoPiloto NaoPassaDaqui()
        {
            string motivo = Corpo.EhInterior(_destino.Value)
                ? Texto.De("O carro só vem até aqui: o destino fica dentro de um prédio.")
                : Texto.De("O carro só vem até aqui: não achei passagem pra ele.");
            string falta = AteLa(_destino.Value);
            return new FimDoPiloto(motivo + " " + Texto.De("Desça e siga a pé, faltam {0}. Você está no controle.", falta))
            {
                FaltaIrAPe = true,
                AvisoIndoAPe = motivo + " " + Texto.De("Vou descer e seguir a pé, faltam {0}.", falta),
            };
        }

        public override bool TarefaAindaEhMinha()
        {
            return TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE")
                || TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_WANDER");
        }

        protected override void AplicarVelocidade()
        {
            if (!_encostando)
                _rota.MudarVelocidade(VelocidadeMs);
        }

        private void Passear()
        {
            _destino = null;
            _encostando = false;
            _vaga = null;
            _rota.Passear(VelocidadeMs);
        }
    }
}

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

        // Quem não para em sinal só fica parado assim se bateu.
        private const int PresoMs = 2500;
        private const float RaioDePreso = 2f;
        private const float SaidaMs = 15f;
        private const float NaEsquinaMs = 12f;

        private readonly EstiloDoPiloto _estilo;
        private readonly bool _noLimite;
        private readonly RitmoDoPiloto _ritmo = new RitmoDoPiloto(NaEsquinaMs);
        private readonly DetectorDeEmpacado _empacado = new DetectorDeEmpacado(PresoMs, RaioDePreso);
        private readonly SaidaDeRe _re = new SaidaDeRe();
        private bool _saindoDeRe;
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
            : base(minimaKmh: 10, inicialKmh: EstilosDoPiloto.VelocidadeInicialKmh(estilo), maximaKmh: 250)
        {
            _estilo = estilo;
            _noLimite = EstilosDoPiloto.VaiNoLimite(estilo);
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
            _saindoDeRe = false;
            if (_noLimite)
            {
                ComecarNoLimite(RitmoDoPiloto.LimiteDoCarroKmh(Veiculo));
                _ritmo.Reiniciar();
                _empacado.Reiniciar(Veiculo.Position, Game.GameTime);
                _re.Reiniciar(Veiculo.Position);
            }
            if (EstilosDoPiloto.DirigeComoJogador(_estilo))
                RotaDeCarro.PrepararJogador(Jogador);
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
            Fala.Pedir(_noLimite
                ? Texto.De("Piloto indo pro waypoint, até {0} quilômetros por hora. {1}.", VelocidadeKmh, distancia)
                : Texto.De("Piloto automático indo pro waypoint a {0} quilômetros por hora. {1}.", VelocidadeKmh, distancia));
        }

        public override void IrPara(Vector3 destino)
        {
            _destino = destino;
            _ateOMarcador = _destinoEhMarcador();
            _encostando = false;
            _vaga = null;
            _saindoDeRe = false;
            _rota.IrPara(destino, VelocidadeDeSaida);
        }

        /// <summary>No limite, o ritmo sobe a velocidade logo depois, já sabendo o que tem na frente.</summary>
        private float VelocidadeDeSaida => _noLimite ? Math.Min(VelocidadeMs, Math.Max(Veiculo.Speed, SaidaMs)) : VelocidadeMs;

        public override FimDoPiloto ConferirTodoFrame()
        {
            if (!_noLimite || _encostando || _saindoDeRe)
                return null;

            float? velocidade = _ritmo.Conferir(Veiculo, VelocidadeMs, _destino);
            if (velocidade != null)
                _rota.MudarVelocidade(velocidade.Value);
            return null;
        }

        /// <summary>Bateu e ficou: dá ré e depois retoma a viagem. True enquanto cuida disso.</summary>
        /// <param name="desistiu">Nenhuma ré tirou o carro dali.</param>
        private bool SaindoDeRe(out bool desistiu)
        {
            desistiu = false;
            int agora = Game.GameTime;
            if (!_noLimite || _encostando || _re.DandoRe(agora))
                return _saindoDeRe;

            if (_saindoDeRe)
            {
                _saindoDeRe = false;
                if (_destino == null)
                    Passear();
                else
                    _rota.IrPara(_destino.Value, VelocidadeDeSaida);
                return true;
            }

            // Chegando, parar é o certo.
            if (_destino != null && _rota.DistanciaQueFalta <= RaioDeChegada)
                _empacado.Reiniciar(Veiculo.Position, agora);
            else if (_empacado.Empacou(Veiculo.Position, agora))
            {
                Vector3 antes = Veiculo.Position;
                desistiu = !_re.Tentar(Jogador, Veiculo, _destino ?? antes + Veiculo.ForwardVector, agora, "Piloto");
                _saindoDeRe = !desistiu;
                _empacado.Reiniciar(antes, _re.Ate);
            }

            return _saindoDeRe;
        }

        public override FimDoPiloto Conferir()
        {
            if (SaindoDeRe(out bool desistiu))
                return null;
            if (desistiu)
                return SaidaDeRe.Desistir();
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
            if (EstilosDoPiloto.DirigeComoJogador(_estilo) && Jogador != null && Jogador.Exists())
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

        public override bool TarefaAindaEhMinha() => _saindoDeRe || RotaDeCarro.TarefaAtiva(Jogador);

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
            _rota.Passear(VelocidadeDeSaida);
        }
    }
}

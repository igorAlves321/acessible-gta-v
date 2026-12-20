using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Leva o carro devagar até uma vaga na beira direita da rua, à frente, e
    /// para lá. Só pelo menu Piloto: a tecla do piloto nunca escolhe este jeito.
    /// </summary>
    internal sealed class EstacionarNaVaga : JeitoDeVeiculo
    {
        // Perto assim da vaga e quase parado, o carro está estacionado.
        private const float DistanciaDeParada = 2f;
        private const float RaioDeChegada = 4f;
        private const int ParadoAteRefazerMs = 4000;
        private const int TentativasNaVaga = 3;

        private readonly RotaDeCarro _rota = new RotaDeCarro(
            DistanciaDeParada, RaioDeChegada, ParadoAteRefazerMs, EstilosDoPiloto.Manobrando);
        private readonly Tentativas _tentativas = new Tentativas(TentativasNaVaga);
        private VagaNaRua _vaga;

        /// <summary>Achada ao conferir se dá pra ligar; só vira a vaga de verdade ao partir.</summary>
        private VagaNaRua _vagaAchada;

        public EstacionarNaVaga() : base(minimaKmh: 10, inicialKmh: 20, maximaKmh: 40)
        {
        }

        protected override string AvisoDeQuebra => Texto.De("O carro quebrou.");

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool Serve(Vehicle veiculo) => false;

        /// <summary>Procura a vaga aqui: sem ela não há o que fazer.</summary>
        public override string RecusaParaLigar()
        {
            if (!Veiculos.EhDeRua(Veiculo))
                return Texto.De("Só dá pra estacionar carro, moto ou caminhão.");

            VagaNaRua vaga = BuscaDeVaga.Procurar(Veiculo, out string motivo);
            if (vaga == null)
                return motivo;

            _vagaAchada = vaga;
            return null;
        }

        public override void Partir(Vector3? destino)
        {
            _vaga = _vagaAchada;
            _rota.Preparar(Jogador, Veiculo);
            _tentativas.Reiniciar(Veiculo.Position);
            _rota.IrPara(_vaga.Ponto, VelocidadeMs);
            Fala.Pedir(Texto.De("Estacionando na beira da rua, {0}.", TextoDePosicao.NoChaoAte(_vaga.Ponto)));
            Log.Info("Estacionando: vaga em " + _vaga.Ponto + ".");
        }

        /// <summary>O destino é a vaga, não o mapa.</summary>
        public override void IrPara(Vector3 destino)
        {
        }

        public override FimDoPiloto Conferir()
        {
            switch (_rota.Conferir())
            {
                case AndamentoDaRota.Chegou:
                    return Chegou();
                case AndamentoDaRota.Refeita:
                    return _tentativas.PodeTentar(Veiculo.Position)
                        ? null
                        : new FimDoPiloto(Texto.De("Não consegui chegar na vaga. Ela está a {0}. Você está no controle.",
                            TextoDePosicao.NoChaoAte(_vaga.Ponto)));
                default:
                    return null;
            }
        }

        /// <summary>O piloto do jogo aceita parar a uns metros da vaga: mede a beira antes de dizer que encostou.</summary>
        private FimDoPiloto Chegou()
        {
            float falta = _vaga.Trecho.FaltaAteABeira(Veiculo.Position, Veiculos.Largura(Veiculo));
            Log.Info("Estacionei. Falta de lado: " + falta.ToString("F1") + " m.");

            string texto = Texto.De("Carro estacionado na beira da rua.");
            if (falta > ParadaNaBeira.Encostado)
                texto = Texto.De("Carro parado, mas a {0} da beira da pista.", TextoDeDistancia.Metros(falta));
            else if (falta < -ParadaNaBeira.Encostado)
                texto = Texto.De("Carro parado.");
            return new FimDoPiloto(texto + " " + Texto.De("Você está no controle."));
        }

        public override bool TarefaAindaEhMinha() =>
            TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE");

        protected override void AplicarVelocidade() => _rota.MudarVelocidade(VelocidadeMs);
    }
}

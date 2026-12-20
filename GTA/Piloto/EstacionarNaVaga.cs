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
        private Vector3 _vaga;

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

            Vector3? vaga = BuscaDeVaga.Procurar(Veiculo, out string motivo);
            if (vaga == null)
                return motivo;

            _vaga = vaga.Value;
            return null;
        }

        public override void Partir(Vector3? destino)
        {
            _rota.Preparar(Jogador, Veiculo);
            IrPara(_vaga);
            Fala.Pedir(Texto.De("Estacionando na beira da rua, {0}.", TextoDePosicao.NoChaoAte(_vaga)));
            Log.Info("Estacionando: vaga em " + _vaga + ".");
        }

        public override void IrPara(Vector3 destino)
        {
            _vaga = destino;
            _tentativas.Reiniciar(Veiculo.Position);
            _rota.IrPara(destino, VelocidadeMs);
        }

        public override FimDoPiloto Conferir()
        {
            switch (_rota.Conferir())
            {
                case AndamentoDaRota.Chegou:
                    return new FimDoPiloto(Texto.De("Carro estacionado na beira da rua. Você está no controle."));
                case AndamentoDaRota.Refeita:
                    return _tentativas.PodeTentar(Veiculo.Position)
                        ? null
                        : new FimDoPiloto(Texto.De("Não consegui chegar na vaga. Ela está a {0}. Você está no controle.",
                            TextoDePosicao.NoChaoAte(_vaga)));
                default:
                    return null;
            }
        }

        public override bool TarefaAindaEhMinha() =>
            TarefaDoJogo.EstaAtiva(Jogador, "SCRIPT_TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE");

        protected override void AplicarVelocidade() => _rota.MudarVelocidade(VelocidadeMs);
    }
}

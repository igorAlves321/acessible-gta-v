using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O que é igual em todo veículo: banco do motorista, veículo quebrado e velocidade.</summary>
    internal abstract class JeitoDeVeiculo : JeitoDeIr
    {
        private const int PassoDeVelocidadeKmh = 10;

        private readonly int _minimaKmh;
        private readonly int _maximaKmh;
        private bool _jogadorEscolheu;

        protected JeitoDeVeiculo(int minimaKmh, int inicialKmh, int maximaKmh)
        {
            _minimaKmh = minimaKmh;
            _maximaKmh = maximaKmh;
            VelocidadeKmh = inicialKmh;
        }

        protected Vehicle Veiculo { get; private set; }

        /// <summary>Continua valendo na próxima vez que o piloto for ligado.</summary>
        protected int VelocidadeKmh { get; private set; }

        protected float VelocidadeMs => VelocidadeKmh / TextoDeVelocidade.KmhPorMetroPorSegundo;

        /// <summary>Com artigo, pra começar frase ("O carro").</summary>
        protected abstract string AvisoDeQuebra { get; }

        /// <summary>A última missão dada ao veículo. O carro usa outro tipo de tarefa.</summary>
        protected VehicleMissionType Missao { get; set; }

        public override void Preparar(Ped jogador, Vehicle veiculo)
        {
            base.Preparar(jogador, veiculo);
            Veiculo = veiculo;
            Missao = VehicleMissionType.None;
        }

        /// <summary>Começa no limite deste veículo, a não ser que o jogador já tenha escolhido outra nas setas.</summary>
        protected void ComecarNoLimite(int limiteKmh)
        {
            if (!_jogadorEscolheu)
                VelocidadeKmh = Numeros.Limitar(limiteKmh, _minimaKmh, _maximaKmh);
        }

        public override string MotivoPraParar()
        {
            if (Veiculo == null || !Veiculo.Exists() || Veiculo.IsDead)
                return AvisoDeQuebra;

            // Morto, ele também sai do banco, mas o motivo certo é a morte.
            bool noBanco = Jogador.IsInVehicle(Veiculo) && Veiculo.Driver == Jogador;
            return noBanco || Jogador.IsDead ? null : Texto.De("Você saiu do banco do motorista.");
        }

        public override void MudarVelocidade(int sentido)
        {
            int nova = Numeros.Limitar(VelocidadeKmh + sentido * PassoDeVelocidadeKmh, _minimaKmh, _maximaKmh);
            if (nova == VelocidadeKmh)
            {
                Fala.Pedir(sentido > 0 ? Texto.De("Velocidade máxima.") : Texto.De("Velocidade mínima."));
                return;
            }

            _jogadorEscolheu = true;
            VelocidadeKmh = nova;
            AplicarVelocidade();
            Fala.Pedir(Texto.De("{0} quilômetros por hora", nova) + ".");
        }

        public override bool TarefaAindaEhMinha()
        {
            return Missao != VehicleMissionType.None
                && Veiculo != null && Veiculo.Exists()
                && Function.Call<int>(Hash.GET_ACTIVE_VEHICLE_MISSION_TYPE, Veiculo) == (int)Missao;
        }

        /// <summary>Passa a velocidade nova pra tarefa que já está em andamento.</summary>
        protected abstract void AplicarVelocidade();
    }
}

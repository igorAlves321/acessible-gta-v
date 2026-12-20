using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// No veículo, fala quando a lataria, o motor ou o tanque cai abaixo de 75%,
    /// 50%, 25% e 10%. Fogo no veículo fica com o aviso de fogo dos extras.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoDanoDoVeiculoMs = 300;

        private readonly Intervalo _conferenciaDeDano = new Intervalo(IntervaloDoDanoDoVeiculoMs);
        private readonly VigiaDeDanoDoVeiculo _vigiaDeDano = new VigiaDeDanoDoVeiculo();

        private void TickDanoDoVeiculo()
        {
            if (!_conferenciaDeDano.Passou(Game.GameTime))
                return;

            Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
            if (!_config.Arredores.AvisarDanoDoVeiculo || veiculo == null || veiculo.IsDead)
            {
                _vigiaDeDano.Esquecer();
                return;
            }

            string piorou = _vigiaDeDano.Conferir(veiculo);
            if (piorou != null)
                Fala.Pedir(piorou);
        }
    }
}

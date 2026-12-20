using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Desliga o rádio de todo veículo em que o jogador está, motorista ou não. O
    /// jogo liga o rádio quando o motor pega, então o mod desliga durante uns
    /// segundos a partir de cada vez que o motor liga (ao entrar com ele ligado
    /// também conta). Passado esse tempo, se o jogador ligar o rádio, ele fica
    /// ligado: a opção só tira o rádio que o jogo liga sozinho.
    /// </summary>
    internal sealed class RadioDesligado
    {
        /// <summary>Do motor pegar até o jogo terminar de ligar o rádio, com folga.</summary>
        private const int VigiaDepoisDoMotorMs = 4000;

        private int _veiculoDeAgora;
        private bool _motorEstavaLigado;
        private int _motorLigouEm;

        /// <summary>Chame todo tick. Ligar a opção dentro do veículo conta como entrar nele.</summary>
        public void Atualizar(bool ligado)
        {
            Vehicle veiculo = ligado ? Veiculos.AtualDe(Game.Player.Character) : null;
            if (veiculo == null)
            {
                _veiculoDeAgora = 0;
                return;
            }

            if (veiculo.Handle != _veiculoDeAgora)
            {
                _veiculoDeAgora = veiculo.Handle;
                _motorEstavaLigado = false; // entrar com o motor ligado conta como ele pegar agora
            }

            int agora = Game.GameTime;
            bool motorLigado = veiculo.IsEngineRunning;
            if (motorLigado && !_motorEstavaLigado)
                _motorLigouEm = agora;
            _motorEstavaLigado = motorLigado;

            if (motorLigado && agora - _motorLigouEm <= VigiaDepoisDoMotorMs)
                veiculo.RadioStation = RadioStation.RadioOff;
        }
    }
}

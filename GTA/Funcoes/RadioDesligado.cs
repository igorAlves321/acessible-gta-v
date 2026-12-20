using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Desliga o rádio de todo veículo em que o jogador entra, motorista ou não. O
    /// jogo liga o rádio quando o motor pega, um pouco depois de sentar, então o
    /// mod desliga de novo durante uns segundos. Passado esse tempo, se o jogador
    /// ligar o rádio, ele fica ligado: a opção só tira o rádio da entrada.
    /// </summary>
    internal sealed class RadioDesligado
    {
        /// <summary>Do sentar até o motor pegar e o jogo ligar o rádio, com folga.</summary>
        private const int VigiaDepoisDeEntrarMs = 4000;

        private int _veiculoDeAgora;
        private int _entrouEm;

        /// <summary>Chame todo tick. Ligar a opção dentro do veículo conta como entrar nele.</summary>
        public void Atualizar(bool ligado)
        {
            Vehicle veiculo = ligado ? Veiculos.AtualDe(Game.Player.Character) : null;
            if (veiculo == null)
            {
                _veiculoDeAgora = 0;
                return;
            }

            int agora = Game.GameTime;
            if (veiculo.Handle != _veiculoDeAgora)
            {
                _veiculoDeAgora = veiculo.Handle;
                _entrouEm = agora;
            }

            if (agora - _entrouEm <= VigiaDepoisDeEntrarMs)
                veiculo.RadioStation = RadioStation.RadioOff;
        }
    }
}

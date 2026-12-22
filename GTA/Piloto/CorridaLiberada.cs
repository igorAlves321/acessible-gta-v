using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Se o jogo deixa correr no máximo agora. Em alguns lugares e momentos (dentro de
    /// casa, andando junto de alguém) a missão desliga o botão de correr do jogador a
    /// cada frame; o piloto respeita isso, como quem joga.
    /// </summary>
    internal sealed class CorridaLiberada
    {
        /// <summary>A missão desliga o botão a cada frame, mas nem sempre antes do mod ler: um frame liberado no meio não vale.</summary>
        private const int BloqueioAindaValeMs = 1000;

        private int _bloqueadaEm = -BloqueioAindaValeMs;

        /// <summary>Chamado a cada frame com o piloto ligado.</summary>
        public void Ler(int agora)
        {
            if (!Game.IsControlEnabled(Control.Sprint))
                _bloqueadaEm = agora;
        }

        public bool Liberada(int agora) => agora - _bloqueadaEm >= BloqueioAindaValeMs;

        public void Zerar() => _bloqueadaEm = -BloqueioAindaValeMs;
    }
}

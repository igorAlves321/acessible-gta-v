using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Para o tempo do jogo enquanto o menu está aberto, como o pause de verdade
    /// faz, só que sem congelar os scripts. Assim ninguém ataca o jogador nem o
    /// carro anda sozinho enquanto ele mexe nas configurações.
    /// </summary>
    internal sealed class MundoParado
    {
        private const float Parado = 0f;
        private const float Normal = 1f;

        private bool _parou;
        private float _antes;

        /// <summary>Chame a cada tick com o menu aberto: se uma cena começar, o tempo volta.</summary>
        public void Parar()
        {
            if (NoMeioDeUmaCena())
            {
                Soltar();
                return;
            }

            if (_parou)
                return;

            // Uma missão pode estar em câmera lenta: volta pro que era.
            float agora = Game.TimeScale;
            _antes = agora > Parado ? agora : Normal;
            _parou = true;
            Game.TimeScale = Parado;
        }

        public void Soltar()
        {
            if (!_parou)
                return;

            _parou = false;
            Game.TimeScale = _antes;
        }

        // Cena e troca de personagem têm tempo próprio, e o jogo se perde se ele parar.
        private static bool NoMeioDeUmaCena() =>
            Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
    }
}

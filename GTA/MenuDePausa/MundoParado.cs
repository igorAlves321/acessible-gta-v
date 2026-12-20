using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Deixa o tempo do jogo quase parado enquanto o menu está aberto, perto do
    /// que o pause de verdade faz, só que sem congelar os scripts. Assim ninguém
    /// ataca o jogador nem o carro anda sozinho enquanto ele mexe nas configurações.
    /// </summary>
    internal sealed class MundoParado
    {
        // O jogo não aceita escala zero: ele põe a menor que tem, e o mundo anda bem devagar.
        private const float Parado = 0f;
        private const float Normal = 1f;

        // Uma câmera lenta de missão fica bem acima disso. Abaixo, é o próprio "quase parado"
        // (de um menu anterior, ou de um script que não soltou), e devolver deixaria o mundo
        // se arrastando depois de fechar o menu.
        private const float MenorEscalaDeVerdade = 0.05f;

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
            Game.TimeScale = EscalaValida(_antes) ? _antes : Normal;
        }

        // O jogo só aceita escala até 1, e uma escala perto de zero é a do mundo quase parado.
        private static bool EscalaValida(float escala) => escala >= MenorEscalaDeVerdade && escala <= Normal;

        // Cena e troca de personagem têm tempo próprio, e o jogo se perde se ele parar.
        private static bool NoMeioDeUmaCena() =>
            Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
    }
}

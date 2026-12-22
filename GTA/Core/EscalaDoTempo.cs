using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Muda a velocidade do tempo do jogo e devolve a que estava antes. Uma missão
    /// pode estar em câmera lenta, e ela tem que continuar assim depois.
    /// </summary>
    internal sealed class EscalaDoTempo
    {
        private const float Normal = 1f;

        // Uma câmera lenta de missão fica bem acima disso. Abaixo, é o próprio "quase parado"
        // (de antes, ou de um script que não soltou), e devolver deixaria o mundo se arrastando.
        private const float MenorEscalaDeVerdade = 0.05f;

        private float _antes;

        public bool Mudada { get; private set; }

        /// <summary>Põe a escala, guardando a de antes. Se já está mudada, não faz nada.</summary>
        /// <param name="escala">De 0 a 1. O jogo troca o zero pela menor que aceita.</param>
        public void Mudar(float escala)
        {
            if (Mudada)
                return;

            _antes = Game.TimeScale;
            Mudada = true;
            Game.TimeScale = escala;
        }

        public void Devolver()
        {
            if (!Mudada)
                return;

            Mudada = false;
            Game.TimeScale = EscalaValida(_antes) ? _antes : Normal;
        }

        // O jogo só aceita escala até 1, e uma escala perto de zero é a do mundo quase parado.
        private static bool EscalaValida(float escala) => escala >= MenorEscalaDeVerdade && escala <= Normal;
    }
}

using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Bebida no corpo: o andar cambaleante do próprio jogo, um por estágio, e a
    /// câmera balançando como o jogo faz com quem bebeu.
    /// </summary>
    public sealed class EfeitoDoAlcool : IEfeitoNoCorpo
    {
        // Força do balanço da câmera por estágio. O jogo usa algo perto de 1 no balanço de bêbado.
        private static readonly float[] BalancoPorEstagio = { 0.4f, 0.8f, 1.2f };

        private readonly AndarDeBebado _andar = new AndarDeBebado();
        private float _balanco;

        public int Estagios => Math.Min(AndarDeBebado.NivelMaximo, BalancoPorEstagio.Length);

        public void Aplicar(Ped pessoa, int estagio)
        {
            _andar.Pedir(pessoa, estagio);
            _balanco = BalancoPorEstagio[estagio - 1];
            Balancar();
        }

        public bool Continuar()
        {
            // Outra câmera (mira, celular) pode ter tirado o balanço.
            if (_balanco > 0f && !GameplayCamera.IsShaking)
                Balancar();

            return _andar.Continuar();
        }

        public void Desfazer()
        {
            _andar.Desfazer();
            if (_balanco > 0f)
                GameplayCamera.StopShaking();
            _balanco = 0f;
        }

        private void Balancar() => GameplayCamera.Shake(CameraShake.Drunk, _balanco);
    }
}

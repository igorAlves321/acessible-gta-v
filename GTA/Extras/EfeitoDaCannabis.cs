using GTA;
using GTA.UI;

namespace GtaAcessivel
{
    /// <summary>
    /// Cannabis no corpo: um efeito de tela de droga do próprio jogo, mais forte no
    /// último estágio. Não mexe no andar, que fica com a bebida.
    /// </summary>
    public sealed class EfeitoDaCannabis : IEfeitoNoCorpo
    {
        // Um por estágio, da lista de efeitos de tela do SHVDN. Escolha a conferir no jogo.
        private static readonly ScreenEffect[] TelaPorEstagio =
        {
            ScreenEffect.DrugsDrivingIn,
            ScreenEffect.DrugsDrivingIn,
            ScreenEffect.DrugsTrevorClownsFight,
        };

        private ScreenEffect? _emUso;

        public static int EstagioMaximo => TelaPorEstagio.Length;

        public void Aplicar(Ped pessoa, int estagio)
        {
            ScreenEffect nova = TelaPorEstagio[estagio - 1];
            if (nova == _emUso)
                return;

            Desfazer();
            _emUso = nova;
            Ligar();
        }

        public bool Continuar()
        {
            // Uma cena ou a troca de câmera pode ter apagado o efeito.
            if (_emUso.HasValue && !Screen.IsEffectActive(_emUso.Value))
                Ligar();

            return true;
        }

        public void Desfazer()
        {
            if (_emUso.HasValue)
                Screen.StopEffect(_emUso.Value);
            _emUso = null;
        }

        private void Ligar() => Screen.StartEffect(_emUso.Value, 0, true);
    }
}

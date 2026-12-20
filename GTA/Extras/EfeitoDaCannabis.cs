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

        /// <summary>Se o efeito não aparece nesse tempo, o jogo recusou.</summary>
        private const int EsperaPeloJogoMs = 5000;

        private ScreenEffect? _emUso;
        private int _ligadoEm;
        private bool _visto;

        public int Estagios => TelaPorEstagio.Length;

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
            if (!_emUso.HasValue)
                return true;

            if (Screen.IsEffectActive(_emUso.Value))
            {
                _visto = true;
                return true;
            }

            // Já esteve ligado: uma troca de câmera pode ter apagado, então liga de novo.
            if (_visto)
                Ligar();

            return Game.GameTime - _ligadoEm < EsperaPeloJogoMs;
        }

        public void Desfazer()
        {
            if (_emUso.HasValue)
                Screen.StopEffect(_emUso.Value);
            _emUso = null;
        }

        private void Ligar()
        {
            Screen.StartEffect(_emUso.Value, 0, true);
            _ligadoEm = Game.GameTime;
            _visto = false;
        }
    }
}

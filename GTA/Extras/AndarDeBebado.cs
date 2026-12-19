using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Troca o jeito de andar do jogador pelo cambaleante do próprio jogo, e devolve o normal.</summary>
    public sealed class AndarDeBebado
    {
        private const int EsperaPeloJogoMs = 5000;

        /// <summary>Segundos pra passar de um jeito de andar pro outro.</summary>
        private const float Transicao = 0.5f;

        // Um por nível, do mais leve pro mais forte.
        private static readonly string[] PorNivel =
        {
            "move_m@drunk@slightlydrunk",
            "move_m@drunk@moderatedrunk",
            "move_m@drunk@verydrunk",
        };

        private Ped _pessoa;
        private string _emUso;
        private string _carregando;
        private int _pedidoEm;

        public static int NivelMaximo => PorNivel.Length;

        /// <param name="nivel">De 1 até NivelMaximo.</param>
        public void Pedir(Ped pessoa, int nivel)
        {
            string novo = PorNivel[nivel - 1];
            if (novo == (_carregando ?? _emUso))
                return;

            LargarPedido();
            _pessoa = pessoa;
            _carregando = novo;
            _pedidoEm = Game.GameTime;
        }

        /// <summary>O jogo carrega a animação aos poucos. Devolve false se ele não entregou a tempo.</summary>
        public bool Continuar()
        {
            if (_carregando == null)
                return true;

            Function.Call(Hash.REQUEST_CLIP_SET, _carregando);
            if (Function.Call<bool>(Hash.HAS_CLIP_SET_LOADED, _carregando))
            {
                Vestir();
                return true;
            }

            return Game.GameTime - _pedidoEm < EsperaPeloJogoMs;
        }

        /// <summary>Devolve o andar normal, só se foi trocado aqui.</summary>
        public void Desfazer()
        {
            LargarPedido();
            if (_emUso == null)
                return;

            string emUso = _emUso;
            _emUso = null;
            if (_pessoa.Exists())
            {
                Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, _pessoa, Transicao);
                Function.Call(Hash.SET_PED_IS_DRUNK, _pessoa, false);
            }

            Soltar(emUso);
        }

        private void Vestir()
        {
            string anterior = _emUso;
            _emUso = _carregando;
            _carregando = null;

            Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, _pessoa, _emUso, Transicao);
            Function.Call(Hash.SET_PED_IS_DRUNK, _pessoa, true);
            Soltar(anterior);
        }

        private void LargarPedido()
        {
            Soltar(_carregando);
            _carregando = null;
        }

        private static void Soltar(string animacao)
        {
            if (animacao != null)
                Function.Call(Hash.REMOVE_CLIP_SET, animacao);
        }
    }
}

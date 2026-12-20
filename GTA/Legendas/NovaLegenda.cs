namespace GtaAcessivel
{
    /// <summary>
    /// Diz se o texto da legenda é uma linha nova. O jogo deixa a última linha na
    /// memória depois que ela some, e a mesma linha pode voltar ("Vamos!" duas
    /// vezes). Por isso: texto diferente é novo; texto igual só é novo se a legenda
    /// saiu da tela por um tempo e voltou.
    /// </summary>
    internal sealed class NovaLegenda
    {
        // Uma piscada da legenda na tela não conta como sumir.
        private const int ForaDaTelaMs = 300;

        private readonly Persistencia _fora = new Persistencia();
        private string _ultima;
        private bool _sumiu;

        /// <summary>Começa do que está na memória agora, sem tomar como novo: senão, ao ligar, sairia uma linha velha.</summary>
        public void Comecar(string cru)
        {
            _ultima = cru;
            _sumiu = false;
            _fora.Zerar();
        }

        /// <param name="naTela">Se o jogo diz que tem legenda na tela agora.</param>
        public bool EhNova(string cru, bool naTela, int agora)
        {
            if (_fora.Durou(!naTela, agora, ForaDaTelaMs))
                _sumiu = true;

            if (string.IsNullOrWhiteSpace(cru))
                return false;

            bool voltou = cru == _ultima && _sumiu && naTela;
            if (cru == _ultima && !voltou)
                return false;

            _ultima = cru;
            _sumiu = false;
            return true;
        }
    }
}

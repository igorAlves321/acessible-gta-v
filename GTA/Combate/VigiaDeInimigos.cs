namespace GtaAcessivel
{
    public enum AvisoDeInimigos
    {
        Nenhum,

        /// <summary>Não tinha ninguém e agora tem.</summary>
        PerigoNovo,

        NumeroMudou,

        /// <summary>Não tem mais ninguém por perto, mas a polícia ainda procura o jogador.</summary>
        SumiramMasProcurado,

        PerigoAcabou,
    }

    /// <summary>
    /// Decide quando a contagem de inimigos merece fala. O primeiro inimigo fala
    /// na hora; depois, só número que se firmou, pra alguém entrando e saindo do
    /// alcance não fazer o mod falar sem parar.
    /// </summary>
    public sealed class VigiaDeInimigos
    {
        private const int NumeroFirmeMs = 1000;
        private const int IntervaloEntreFalasMs = 3000;
        private const int EsperaPraAcabarMs = 4000;

        private int _ultimoNumero;
        private int _mudouEm;
        private int _numeroFalado;
        private int _falouEm;
        private bool _emPerigo;
        private bool _avisouQueSumiram;

        public AvisoDeInimigos Atualizar(int quantos, bool procurado, int agora)
        {
            if (quantos != _ultimoNumero)
            {
                _ultimoNumero = quantos;
                _mudouEm = agora;
            }

            return quantos == 0 ? SemInimigos(procurado, agora) : ComInimigos(quantos, agora);
        }

        public void Esquecer()
        {
            _ultimoNumero = 0;
            _numeroFalado = 0;
            _emPerigo = false;
            _avisouQueSumiram = false;
        }

        private AvisoDeInimigos ComInimigos(int quantos, int agora)
        {
            if (quantos == _numeroFalado)
                return AvisoDeInimigos.Nenhum;

            bool perigoNovo = _numeroFalado == 0;
            bool podeFalar = agora - _mudouEm >= NumeroFirmeMs && agora - _falouEm >= IntervaloEntreFalasMs;
            if (!perigoNovo && !podeFalar)
                return AvisoDeInimigos.Nenhum;

            _numeroFalado = quantos;
            _falouEm = agora;
            _emPerigo = true;
            _avisouQueSumiram = false;
            return perigoNovo ? AvisoDeInimigos.PerigoNovo : AvisoDeInimigos.NumeroMudou;
        }

        private AvisoDeInimigos SemInimigos(bool procurado, int agora)
        {
            if (!_emPerigo || agora - _mudouEm < EsperaPraAcabarMs)
                return AvisoDeInimigos.Nenhum;

            if (!procurado)
            {
                Esquecer();
                return AvisoDeInimigos.PerigoAcabou;
            }

            if (_avisouQueSumiram)
                return AvisoDeInimigos.Nenhum;

            _numeroFalado = 0;
            _avisouQueSumiram = true;
            return AvisoDeInimigos.SumiramMasProcurado;
        }
    }
}

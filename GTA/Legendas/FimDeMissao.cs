namespace GtaAcessivel
{
    internal enum ResultadoDaMissao
    {
        Nenhum,
        Concluida,
        Falhou,
    }

    /// <summary>
    /// Percebe o fim de uma missão. O jogo não diz "falhou" nem o motivo pros
    /// scripts: o motivo só aparece desenhado na tela. Então a conta é esta:
    /// concluída quando toca a música de missão cumprida ou quando sobe o número
    /// de missões concluídas das estatísticas; falhou quando a missão acaba e
    /// nenhum dos dois acontece logo depois.
    /// </summary>
    internal sealed class FimDeMissao
    {
        // Missão que some antes disso foi um piscar do jogo, e não uma missão.
        private const int MissaoMinimaMs = 5000;

        // A música e a estatística podem vir um pouco depois de a missão acabar.
        private const int EsperaDaConclusaoMs = 6000;

        // A música toca uma vez por missão; se ela voltar logo, é a mesma conclusão.
        private const int MesmaConclusaoMs = 30000;

        private bool _comecou;
        private bool _ativa;
        private bool _tocando;
        private int _ativaDesde;
        private int? _concluidasAntes;
        private int? _acabouEm;
        private int? _concluidaEm;

        /// <summary>Esquece o que viu: a próxima chamada só toma nota de como está.</summary>
        public void Zerar()
        {
            _comecou = false;
            _acabouEm = null;
        }

        /// <param name="missaoAtiva">Se o jogo diz que há missão agora.</param>
        /// <param name="musicaDeConclusao">Se a música de missão cumprida está tocando.</param>
        /// <param name="concluidas">Missões concluídas nas estatísticas, ou null se o jogo não respondeu.</param>
        public ResultadoDaMissao Atualizar(bool missaoAtiva, bool musicaDeConclusao, int? concluidas, int agora)
        {
            if (!_comecou)
            {
                _comecou = true;
                _ativa = missaoAtiva;
                _tocando = musicaDeConclusao;
                _ativaDesde = agora;
                _concluidasAntes = concluidas;
                return ResultadoDaMissao.Nenhum;
            }

            bool comecouAMusica = musicaDeConclusao && !_tocando;
            _tocando = musicaDeConclusao;

            AcompanharAMissao(missaoAtiva, concluidas, agora);

            bool subiuAContagem = concluidas > _concluidasAntes;
            if (concluidas != null)
                _concluidasAntes = concluidas;

            if (comecouAMusica || subiuAContagem)
                return Concluiu(comecouAMusica, agora);

            if (_acabouEm == null || agora - _acabouEm.Value < EsperaDaConclusaoMs)
                return ResultadoDaMissao.Nenhum;

            _acabouEm = null;
            Log.Info("Fim de missão: acabou sem música de conclusão e sem subir a contagem. Falhou.");
            return ResultadoDaMissao.Falhou;
        }

        private void AcompanharAMissao(bool missaoAtiva, int? concluidas, int agora)
        {
            if (missaoAtiva == _ativa)
                return;

            _ativa = missaoAtiva;
            if (missaoAtiva)
            {
                _ativaDesde = agora;
                Log.Info("Fim de missão: começou uma missão. Concluídas até agora: " + (concluidas?.ToString() ?? "?") + ".");
                return;
            }

            int durou = agora - _ativaDesde;
            bool acabouDeConcluir = _concluidaEm != null && agora - _concluidaEm.Value < EsperaDaConclusaoMs;
            Log.Info("Fim de missão: a missão acabou depois de " + durou / 1000 + " s."
                + (acabouDeConcluir ? " Já tinha sido concluída." : ""));
            if (durou >= MissaoMinimaMs && !acabouDeConcluir)
                _acabouEm = agora;
        }

        private ResultadoDaMissao Concluiu(bool pelaMusica, int agora)
        {
            _acabouEm = null;
            bool repetida = _concluidaEm != null && agora - _concluidaEm.Value < MesmaConclusaoMs;
            Log.Info("Fim de missão: " + (pelaMusica ? "tocou a música de conclusão" : "subiu a contagem de concluídas")
                + (repetida ? ", da mesma conclusão." : "."));
            if (repetida)
                return ResultadoDaMissao.Nenhum;

            _concluidaEm = agora;
            return ResultadoDaMissao.Concluida;
        }
    }
}

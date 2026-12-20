namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quando uma missão é concluída: toca a música de missão cumprida ou
    /// sobe o número de missões concluídas das estatísticas.
    ///
    /// Falhar o jogo não diz pros scripts, e a missão acabar sem conclusão não prova
    /// nada: minijogos, atividades e a marca de missão piscando também acabam assim.
    /// Por isso aqui o fim sem conclusão só vai pro log. Quem diz "Missão falhou" é
    /// a morte ou a prisão com a missão ativa ou recém-acabada (AvisosDeFim).
    /// </summary>
    internal sealed class FimDeMissao
    {
        // A música toca uma vez por missão; se ela voltar logo, ou a estatística subir junto, é a mesma conclusão.
        private const int MesmaConclusaoMs = 30000;

        private const int MsPorSegundo = 1000;

        // A marca de missão cai no mesmo instante da tela de morto ou de preso, e a leitura
        // dessas telas pode chegar um tick depois. 5 s cobre esse atraso com folga, e é curto
        // pra uma morte bem depois do fim de um minijogo não virar "Missão falhou".
        private const int FimRecenteMs = 5000;

        private bool _comecou;
        private bool _ativa;
        private bool _tocando;
        private int _ativaDesde;
        private int? _acabouEm;
        private int? _concluidasAntes;
        private int? _concluidaEm;

        /// <summary>True se a missão de agora (ou a última) já foi concluída: aí nada dela é "falhou".</summary>
        public bool ConcluiuEstaMissao { get; private set; }

        /// <summary>True com missão ativa, ou se ela acabou há menos de 5 s (a marca cai junto da morte ou da prisão).</summary>
        public bool AtivaHaPouco(int agora) => _ativa || (_acabouEm != null && agora - _acabouEm.Value < FimRecenteMs);

        /// <summary>Esquece o que viu: a próxima chamada só toma nota de como está.</summary>
        public void Zerar() => _comecou = false;

        /// <param name="missaoAtiva">Se o jogo diz que há missão agora.</param>
        /// <param name="musicaDeConclusao">Se a música de missão cumprida está tocando.</param>
        /// <param name="concluidas">Missões concluídas nas estatísticas, ou null se o jogo não respondeu.</param>
        /// <returns>True quando uma missão acabou de ser concluída.</returns>
        public bool Atualizar(bool missaoAtiva, bool musicaDeConclusao, int? concluidas, int agora)
        {
            if (!_comecou)
            {
                _comecou = true;
                _ativa = missaoAtiva;
                _tocando = musicaDeConclusao;
                _ativaDesde = agora;
                _acabouEm = null;
                _concluidasAntes = concluidas;
                ConcluiuEstaMissao = false;
                return false;
            }

            bool comecouAMusica = musicaDeConclusao && !_tocando;
            _tocando = musicaDeConclusao;

            AcompanharAMissao(missaoAtiva, concluidas, agora);

            bool subiuAContagem = concluidas > _concluidasAntes;
            if (concluidas != null)
                _concluidasAntes = concluidas;

            return (comecouAMusica || subiuAContagem) && Concluiu(comecouAMusica, agora);
        }

        private void AcompanharAMissao(bool missaoAtiva, int? concluidas, int agora)
        {
            if (missaoAtiva == _ativa)
                return;

            _ativa = missaoAtiva;
            if (missaoAtiva)
            {
                _ativaDesde = agora;
                _acabouEm = null;
                ConcluiuEstaMissao = false;
                Log.Info("Fim de missão: começou uma missão. Concluídas até agora: " + (concluidas?.ToString() ?? "?") + ".");
                return;
            }

            _acabouEm = agora;
            Log.Info("Fim de missão: a missão acabou depois de " + (agora - _ativaDesde) / MsPorSegundo + " s, "
                + (ConcluiuEstaMissao ? "concluída." : "sem sinal de conclusão até agora. Não falo nada."));
        }

        /// <returns>False se é a mesma conclusão de antes.</returns>
        private bool Concluiu(bool pelaMusica, int agora)
        {
            bool repetida = _concluidaEm != null && agora - _concluidaEm.Value < MesmaConclusaoMs;
            Log.Info("Fim de missão: " + (pelaMusica ? "tocou a música de conclusão" : "subiu a contagem de concluídas")
                + (repetida ? ", da mesma conclusão." : "."));

            // Mesmo com a marca de missão já apagada: a próxima missão zera ao começar.
            ConcluiuEstaMissao = true;
            if (repetida)
                return false;

            _concluidaEm = agora;
            return true;
        }
    }
}

using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Com o jogador procurado, fala quantos policiais e helicópteros da polícia
    /// estão por perto quando esse número muda. Vale a pé e no veículo.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaContagemDaPoliciaMs = 1000;

        /// <summary>Numa perseguição o número sobe e desce a todo instante: só fala o que durou.</summary>
        private const int DuracaoDaContagemDaPoliciaMs = 2000;

        /// <summary>Menor espaço entre duas falas, pra não cobrir os outros avisos no meio da fuga.</summary>
        private const int EspacoEntreFalasDaPoliciaMs = 8000;

        private readonly Intervalo _contagemDaPolicia = new Intervalo(IntervaloDaContagemDaPoliciaMs);
        private readonly MudancaEstavel<ContagemDaPolicia> _policiaPorPerto =
            new MudancaEstavel<ContagemDaPolicia>(DuracaoDaContagemDaPoliciaMs);

        private ContagemDaPolicia _policiaAFalar;
        private ContagemDaPolicia _policiaFalada;
        private bool _temPoliciaAFalar;
        private int _falouDaPoliciaEm;

        private void TickPolicia()
        {
            int agora = Game.GameTime;
            if (!_contagemDaPolicia.Passou(agora))
                return;

            if (!_config.Arredores.AvisarPolicia || Game.Player.WantedLevel <= 0)
            {
                // Fica valendo "nenhum": os primeiros policiais da próxima fuga contam como mudança.
                _policiaPorPerto.Mudou(ContagemDaPolicia.Nenhuma, agora);
                _policiaFalada = ContagemDaPolicia.Nenhuma;
                _temPoliciaAFalar = false;
                return;
            }

            ContagemDaPolicia contagem = ContagemDaPolicia.Contar(Game.Player.Character);
            if (_policiaPorPerto.Mudou(contagem, agora))
            {
                // Se voltou ao número já falado durante a espera, não há novidade.
                _policiaAFalar = contagem;
                _temPoliciaAFalar = !contagem.Equals(_policiaFalada);
            }

            if (_temPoliciaAFalar && agora - _falouDaPoliciaEm >= EspacoEntreFalasDaPoliciaMs)
            {
                _temPoliciaAFalar = false;
                _falouDaPoliciaEm = agora;
                _policiaFalada = _policiaAFalar;
                Fala.Pedir(_policiaAFalar.Descrever());
            }
        }
    }
}

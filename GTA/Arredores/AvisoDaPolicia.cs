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

        /// <summary>
        /// Numa perseguição o número muda quase todo segundo. Basta ele ficar
        /// diferente do já falado por esse tempo, mesmo variando no meio.
        /// </summary>
        private const int DiferencaQueValeMs = 2000;

        /// <summary>Menor espaço entre duas falas, pra não cobrir os outros avisos no meio da fuga.</summary>
        private const int EspacoEntreFalasDaPoliciaMs = 8000;

        private readonly Intervalo _contagemDaPolicia = new Intervalo(IntervaloDaContagemDaPoliciaMs);
        private readonly Persistencia _policiaDiferente = new Persistencia();
        private ContagemDaPolicia _policiaFalada;
        private int _falouDaPoliciaEm;

        private void TickPolicia()
        {
            int agora = Game.GameTime;
            if (!_contagemDaPolicia.Passou(agora))
                return;

            if (!_config.Arredores.AvisarPolicia || Game.Player.WantedLevel <= 0)
            {
                // Fica valendo "nenhum": os primeiros policiais da próxima fuga já são novidade.
                _policiaFalada = ContagemDaPolicia.Nenhuma;
                _policiaDiferente.Zerar();
                return;
            }

            ContagemDaPolicia contagem = ContagemDaPolicia.Contar(Game.Player.Character);
            bool diferente = _policiaDiferente.Durou(!contagem.Equals(_policiaFalada), agora, DiferencaQueValeMs);
            if (!diferente || agora - _falouDaPoliciaEm < EspacoEntreFalasDaPoliciaMs)
                return;

            // Fala a última leitura, a mais próxima do que está acontecendo agora.
            _policiaFalada = contagem;
            _falouDaPoliciaEm = agora;
            _policiaDiferente.Zerar();
            Fala.Pedir(contagem.Descrever());
        }
    }
}

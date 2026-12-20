using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Os avisos grandes que o jogo só desenha na tela: missão concluída, missão
    /// falhou, morto e preso. "Missão falhou" só sai com prova: o jogador morreu ou
    /// foi preso com a missão ativa e ainda não concluída. As outras falhas ("Lamar
    /// morreu") o jogo não passa pros scripts, e o mod fica quieto.
    /// </summary>
    public partial class ModPrincipal
    {
        // O aviso grande fica segundos na tela: 200 ms é cedo o bastante.
        private const int IntervaloDosAvisosDeFimMs = 200;

        // Michael, Franklin e Trevor: cada um conta as missões dele.
        private const int PersonagensDaHistoria = 3;

        private static readonly Estatistica MissoesConcluidas =
            Estatistica.Quantidade("Missões concluídas", "MISSIONS_PASSED");

        private readonly Intervalo _checarAvisosDeFim = new Intervalo(IntervaloDosAvisosDeFimMs);
        private readonly FimDeMissao _fimDeMissao = new FimDeMissao();
        private readonly MorteOuPrisao _morteOuPrisao = new MorteOuPrisao();

        private void TickAvisosDeFim()
        {
            // Carregar um jogo salvo muda a contagem de missões sem missão nenhuma.
            if (!Legendas.AvisarFimDeMissao || Game.IsLoading)
            {
                _fimDeMissao.Zerar();
                return;
            }

            if (MenuDePausaAberto || !_checarAvisosDeFim.Passou(Relogio.Agora))
                return;

            int agora = Relogio.Agora;
            bool missaoAtiva = Game.IsMissionActive;

            // A missão primeiro: uma conclusão neste mesmo instante já conta.
            if (_fimDeMissao.Atualizar(missaoAtiva, MusicaDeMissaoCumprida, TotalDeMissoesConcluidas(), agora))
                Fala.Pedir(Texto.De("Missão concluída."));

            FimDoJogador fim = _morteOuPrisao.Atualizar(Game.Player.IsDead, JogadorPreso, agora);
            if (fim == FimDoJogador.Nenhum)
                return;

            // A marca de missão some junto da tela de morto ou preso: a que acabou agora ainda conta.
            bool tinhaMissao = missaoAtiva || _fimDeMissao.AtivaHaPouco(agora);
            FalarFimDoJogador(fim, tinhaMissao && !_fimDeMissao.ConcluiuEstaMissao);
        }

        // Com false, só vale quando a tela de preso aparece (doc de IS_PLAYER_BEING_ARRESTED no
        // citizenfx/natives). Com true, já valeria de mãos pra cima, e quem ainda escapa ouviria "Preso.".
        // O Interrupcao e o MomentoDoJogo usam true de propósito: lá o que conta é o jogo ter tomado o controle.
        private static bool JogadorPreso => Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, false);

        private static bool MusicaDeMissaoCumprida => Function.Call<bool>(Hash.IS_MISSION_COMPLETE_PLAYING);

        /// <summary>A soma dos três personagens, ou null se o jogo não respondeu por algum.</summary>
        private static int? TotalDeMissoesConcluidas()
        {
            int total = 0;
            for (int personagem = 0; personagem < PersonagensDaHistoria; personagem++)
            {
                int? doPersonagem = MissoesConcluidas.Numero(personagem);
                if (doPersonagem == null)
                    return null;
                total += doPersonagem.Value;
            }

            return total;
        }

        /// <param name="falhouAMissao">Morte e prisão no meio de uma missão sempre fazem ela falhar.</param>
        private static void FalarFimDoJogador(FimDoJogador fim, bool falhouAMissao)
        {
            string texto = fim == FimDoJogador.Morto ? Texto.De("Morto.") : Texto.De("Preso.");
            if (falhouAMissao)
            {
                texto += " " + Texto.De("Missão falhou.");
                Log.Info("Fim de missão: " + (fim == FimDoJogador.Morto ? "morte" : "prisão") + " com a missão ativa. Falhou.");
            }

            Fala.Pedir(texto, PrioridadeDaFala.Critica);
        }
    }
}

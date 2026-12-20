using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Os avisos grandes que o jogo só desenha na tela: missão concluída, missão
    /// falhou, morto e preso. O motivo da falha ("Lamar morreu") o jogo não passa
    /// pros scripts, então o mod diz só "Missão falhou".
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
            FalarFimDoJogador(_morteOuPrisao.Atualizar(Game.Player.IsDead, JogadorSendoPreso, agora));
            FalarFimDeMissao(_fimDeMissao.Atualizar(Game.IsMissionActive, MusicaDeMissaoCumprida,
                TotalDeMissoesConcluidas(), agora));
        }

        private static bool JogadorSendoPreso => Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true);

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

        private static void FalarFimDoJogador(FimDoJogador fim)
        {
            if (fim == FimDoJogador.Morto)
                Fala.Pedir(Texto.De("Morto."), PrioridadeDaFala.Critica);
            else if (fim == FimDoJogador.Preso)
                Fala.Pedir(Texto.De("Preso."), PrioridadeDaFala.Critica);
        }

        private static void FalarFimDeMissao(ResultadoDaMissao resultado)
        {
            if (resultado == ResultadoDaMissao.Concluida)
                Fala.Pedir(Texto.De("Missão concluída."));
            else if (resultado == ResultadoDaMissao.Falhou)
                Fala.Pedir(Texto.De("Missão falhou."));
        }
    }
}

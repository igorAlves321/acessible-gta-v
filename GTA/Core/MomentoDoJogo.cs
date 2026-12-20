using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Diz se dá pra mexer no jogo agora, ou por que não dá.</summary>
    public static class MomentoDoJogo
    {
        /// <summary>Cena, troca de personagem ou missão mandando no jogador.</summary>
        public static bool JogoNoControle =>
            Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING)
            || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS)
            || !Game.Player.CanControlCharacter;

        /// <summary>O motivo pra não agir agora, pronto pra ser falado, ou null se pode.</summary>
        public static string MotivoPraNaoAgir()
        {
            if (Game.IsLoading || Game.IsPaused)
                return Texto.De("Espere o jogo voltar.");

            Ped eu = Game.Player.Character;
            if (!eu.Exists() || eu.IsDead)
                return Texto.De("Você está morto. Espere voltar.");
            if (Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true))
                return Texto.De("A polícia está prendendo você. Espere voltar.");
            if (Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING))
                return Texto.De("Agora não dá, está passando uma cena.");
            if (Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
                return Texto.De("Agora não dá, está trocando de personagem.");

            return Game.Player.CanControlCharacter ? null : Texto.De("Agora não dá, o jogo está no controle do personagem.");
        }

        /// <summary>Como MotivoPraNaoAgir, e também recusa em missão, pra não estragar o que ela montou.</summary>
        public static string MotivoPraNaoAgirForaDeMissao() =>
            MotivoPraNaoAgir() ?? (Game.IsMissionActive ? Texto.De("Agora não dá, você está numa missão.") : null);
    }
}

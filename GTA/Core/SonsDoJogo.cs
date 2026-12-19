using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Os sons de navegar que o próprio jogo usa nos menus dele. Só na thread do script.</summary>
    public static class SonsDoJogo
    {
        private const string ConjuntoDosMenus = "HUD_FRONTEND_DEFAULT_SOUNDSET";
        private const int SemNumero = -1; // o jogo escolhe o canal e solta sozinho

        public static void Andar() => Tocar("NAV_UP_DOWN");

        public static void MudarDeLado() => Tocar("NAV_LEFT_RIGHT");

        public static void Escolher() => Tocar("SELECT");

        public static void Voltar() => Tocar("BACK");

        private static void Tocar(string som) =>
            Function.Call(Hash.PLAY_SOUND_FRONTEND, SemNumero, som, ConjuntoDosMenus, true);
    }
}

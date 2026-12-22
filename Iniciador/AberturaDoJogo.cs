using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace GtaAcessivel.Iniciador
{
    /// <summary>
    /// Como abrir o GTA V de cada loja, já sem o BattlEye: com ele, o Script Hook V
    /// não carrega e o mod fica mudo. A opção é da própria Rockstar, vale só pra essa
    /// abertura, e sem o BattlEye o jogo não deixa entrar no GTA Online.
    /// </summary>
    internal static class AberturaDoJogo
    {
        private const string IdSteam = "271590";
        private const string SemBattlEye = "-nobattleye";
        private const string ExeDoBattlEye = "GTA5_BE";

        /// <summary>O que rodar pra abrir o jogo dessa pasta, ou null se não há como.</summary>
        public static ProcessStartInfo Montar(string pastaDoJogo)
        {
            if (pastaDoJogo.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0)
                return PelaSteam();

            string playGta = Path.Combine(pastaDoJogo, "PlayGTAV.exe");
            return File.Exists(playGta)
                ? new ProcessStartInfo(playGta, SemBattlEye) { WorkingDirectory = pastaDoJogo }
                : null;
        }

        /// <summary>O jogo está abrindo com o BattlEye mesmo assim?</summary>
        public static bool BattlEyeAberto() => Process.GetProcessesByName(ExeDoBattlEye).Length > 0;

        private static ProcessStartInfo PelaSteam()
        {
            string steam = ExeDaSteam();
            // Pelo endereço steam:// com opções, a Steam abre uma janela de confirmação; pelo exe, não.
            return steam != null
                ? new ProcessStartInfo(steam, "-applaunch " + IdSteam + " " + SemBattlEye)
                : new ProcessStartInfo("steam://rungameid/" + IdSteam) { UseShellExecute = true };
        }

        private static string ExeDaSteam()
        {
            using (RegistryKey chave = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
            {
                string exe = (chave?.GetValue("SteamExe") as string)?.Replace('/', '\\');
                return !string.IsNullOrEmpty(exe) && File.Exists(exe) ? exe : null;
            }
        }
    }
}

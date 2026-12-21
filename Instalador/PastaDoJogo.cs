using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// Acha a pasta do GTA V Legacy: a do próprio instalador, a da Steam (em
    /// qualquer biblioteca), a do launcher da Rockstar e a da Epic. Só lê o
    /// registro e os arquivos dos launchers, sem mudar nada.
    /// </summary>
    internal static class PastaDoJogo
    {
        public const string ExeLegacy = "GTA5.exe";
        public const string ExeEnhanced = "GTA5_Enhanced.exe";

        private const string PastaNaSteam = @"steamapps\common\Grand Theft Auto V";

        /// <summary>A pasta tem o GTA V Legacy?</summary>
        public static bool EhDoLegacy(string pasta) =>
            !string.IsNullOrWhiteSpace(pasta) && File.Exists(Path.Combine(pasta, ExeLegacy));

        /// <summary>A pasta tem só o Enhanced, que o Script Hook V não roda?</summary>
        public static bool EhSoDoEnhanced(string pasta) =>
            !EhDoLegacy(pasta) && !string.IsNullOrWhiteSpace(pasta) && File.Exists(Path.Combine(pasta, ExeEnhanced));

        /// <summary>Todas as pastas candidatas, sem repetir, na ordem em que valem.</summary>
        public static List<string> Candidatas()
        {
            var pastas = new List<string> { AppDomain.CurrentDomain.BaseDirectory };
            pastas.AddRange(DaSteam());
            pastas.AddRange(DaRockstar());
            pastas.AddRange(DaEpic());

            return pastas
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.TrimEnd('\\', '/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>A primeira candidata com o Legacy, ou null.</summary>
        public static string Achar() => Candidatas().FirstOrDefault(EhDoLegacy);

        /// <summary>Tira aspas e espaços de um caminho digitado ou colado.</summary>
        public static string Limpar(string digitado) => (digitado ?? "").Trim().Trim('"').Trim();

        private static IEnumerable<string> DaSteam()
        {
            string steam = LerRegistro(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath")
                ?? LerRegistro(RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath");
            if (steam == null)
                yield break;

            yield return Path.Combine(steam, PastaNaSteam);

            // As outras bibliotecas da Steam ficam listadas nesse arquivo, uma linha "path" por biblioteca.
            string lista = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(lista))
                yield break;

            foreach (Match linha in Regex.Matches(SemErro(() => File.ReadAllText(lista)) ?? "", "\"path\"\\s+\"([^\"]+)\""))
                yield return Path.Combine(linha.Groups[1].Value.Replace(@"\\", @"\"), PastaNaSteam);
        }

        private static IEnumerable<string> DaRockstar()
        {
            yield return LerRegistro(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Rockstar Games\Grand Theft Auto V", "InstallFolder");
        }

        /// <summary>A Epic guarda um arquivo por jogo instalado, com a pasta em "InstallLocation".</summary>
        private static IEnumerable<string> DaEpic()
        {
            string manifestos = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                @"Epic\EpicGamesLauncher\Data\Manifests");
            if (!Directory.Exists(manifestos))
                yield break;

            foreach (string arquivo in Directory.GetFiles(manifestos, "*.item"))
            {
                Match local = Regex.Match(SemErro(() => File.ReadAllText(arquivo)) ?? "", "\"InstallLocation\"\\s*:\\s*\"([^\"]+)\"");
                if (local.Success)
                    yield return local.Groups[1].Value.Replace(@"\\", @"\");
            }
        }

        private static string LerRegistro(RegistryHive raiz, string chave, string valor)
        {
            return SemErro(() =>
            {
                using (RegistryKey baseDoRegistro = RegistryKey.OpenBaseKey(raiz, RegistryView.Registry64))
                using (RegistryKey aberta = baseDoRegistro.OpenSubKey(chave))
                    return aberta?.GetValue(valor) as string;
            });
        }

        /// <summary>Um launcher com arquivo estranho não pode impedir de achar o jogo pelos outros.</summary>
        private static string SemErro(Func<string> ler)
        {
            try
            {
                return ler();
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}

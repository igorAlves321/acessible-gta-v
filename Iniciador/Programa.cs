using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;

namespace GtaAcessivel.Iniciador
{
    /// <summary>
    /// Abre o GTA V e fala o que está acontecendo nas partes em que o mod
    /// ainda não roda (antes do modo história carregar) ou já parou (depois
    /// que o jogo fecha). Fica na pasta do GTA5.exe.
    /// </summary>
    internal static class Programa
    {
        private const string IdSteam = "271590";
        private static readonly TimeSpan EsperaMaximaParaAbrir = TimeSpan.FromMinutes(5);

        private static readonly string PastaDoJogo = AppDomain.CurrentDomain.BaseDirectory;

        [STAThread]
        private static int Main()
        {
            Idioma.Definir(IdiomaDaConfiguracao());
            bool temFala = IniciarFala();
            try
            {
                if (JogoAberto() != null)
                {
                    Falar(Texto.De("O GTA V já está aberto."));
                    return 0;
                }

                DateTime inicio = DateTime.Now;
                Falar(Texto.De("Abrindo o GTA V. A fala do mod começa quando o modo história terminar de carregar. Escolha sempre o modo história."));

                if (!AbrirJogo())
                {
                    Falar(Texto.De("Não consegui abrir o GTA V. Coloque o iniciador na pasta do jogo, junto do GTA5.exe."));
                    return 1;
                }

                Process jogo = EsperarJogoAbrir();
                if (jogo == null)
                {
                    Falar(Texto.De("O GTA V não abriu depois de cinco minutos. O iniciador vai fechar."));
                    return 1;
                }

                jogo.WaitForExit();

                if (EntrouNoOnline(inicio))
                    Falar(Texto.De("O GTA V fechou porque entrou no GTA Online. Não é possível jogar online com o mod ligado. Abra de novo e escolha o modo história."));
                else
                    Falar(Texto.De("O GTA V fechou."));

                return 0;
            }
            finally
            {
                if (temFala)
                {
                    // Dá tempo do leitor terminar a última frase antes de descarregar o Tolk.
                    Thread.Sleep(8000);
                    Tolk.Descarregar();
                }
            }
        }

        /// <summary>
        /// O idioma escolhido no mod, ou o do Windows. Lê só essa linha do arquivo,
        /// pra não carregar o Newtonsoft.Json, que fica na pasta do mod.
        /// </summary>
        private static string IdiomaDaConfiguracao()
        {
            try
            {
                Match escolha = Regex.Match(File.ReadAllText(Caminhos.ArquivoDeConfiguracao),
                    "\"Idioma\"\\s*:\\s*\"([^\"]*)\"");
                return escolha.Success ? escolha.Groups[1].Value : Idioma.Automatico;
            }
            catch (Exception)
            {
                // Na primeira vez o mod ainda não criou o arquivo.
                return Idioma.Automatico;
            }
        }

        private static bool IniciarFala()
        {
            try
            {
                Tolk.TentarSapi(true);
                Tolk.Carregar();
                return true;
            }
            catch (DllNotFoundException)
            {
                // Sem Tolk.dll ao lado do iniciador não há como falar; segue abrindo o jogo.
                return false;
            }
        }

        private static void Falar(string texto)
        {
            try
            {
                Tolk.Falar(texto, true);
            }
            catch (DllNotFoundException)
            {
            }
        }

        /// <summary>
        /// Steam: pela URL do Steam, que respeita a opção de abrir direto no modo história.
        /// Epic e Rockstar: pelo PlayGTAV.exe da pasta do jogo.
        /// </summary>
        private static bool AbrirJogo()
        {
            try
            {
                if (PastaDoJogo.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Process.Start("steam://rungameid/" + IdSteam);
                    return true;
                }

                string playGta = Path.Combine(PastaDoJogo, "PlayGTAV.exe");
                if (!File.Exists(playGta))
                    return false;

                Process.Start(new ProcessStartInfo(playGta) { WorkingDirectory = PastaDoJogo });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static Process EsperarJogoAbrir()
        {
            DateTime limite = DateTime.Now + EsperaMaximaParaAbrir;
            while (DateTime.Now < limite)
            {
                Process jogo = JogoAberto();
                if (jogo != null)
                    return jogo;
                Thread.Sleep(1000);
            }

            return null;
        }

        private static Process JogoAberto()
        {
            Process[] processos = Process.GetProcessesByName("GTA5");
            return processos.Length > 0 ? processos[0] : null;
        }

        /// <summary>O mod grava a marca quando percebe a troca pro Online.</summary>
        private static bool EntrouNoOnline(DateTime inicio)
        {
            try
            {
                return File.Exists(Caminhos.ArquivoMarcaOnline)
                    && File.GetLastWriteTime(Caminhos.ArquivoMarcaOnline) >= inicio;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}

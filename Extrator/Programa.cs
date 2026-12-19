using System;
using System.Collections.Generic;
using System.IO;

namespace GtaAcessivel.Extrator
{
    /// <summary>
    /// Tira o pausemenu.xml de dentro dos arquivos .rpf do GTA V do jogador.
    ///
    /// Uso: rodar uma vez, de dentro da pasta do GTA V, ou passando a pasta:
    ///   ExtratorGtaAcessivel.exe "C:\caminho\do\Grand Theft Auto V"
    ///
    /// Tudo o que ele diz sai como linha de texto simples no console, pra o
    /// leitor de tela ler. Os arquivos tirados vão pra pasta "extraidos", ao
    /// lado do programa. Ele não muda nada na pasta do jogo.
    /// </summary>
    internal static class Programa
    {
        private const string ArquivoProcurado = "pausemenu.xml";

        // Onde procurar, na ordem: o update.rpf tem a versão mais nova.
        private static readonly string[] ArquivosRpf =
        {
            Path.Combine("update", "update.rpf"),
            "common.rpf",
        };

        private static readonly List<string> Registro = new List<string>();

        private static int Main(string[] argumentos)
        {
            // Acentos certos no console, pro leitor de tela ler direito.
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            int codigo;
            try
            {
                codigo = Executar(argumentos);
            }
            catch (Exception ex)
            {
                Dizer("Erro inesperado: " + ex.Message);
                Registro.Add(ex.ToString());
                codigo = 1;
            }

            SalvarRegistro();
            if (!Console.IsInputRedirected && argumentos.Length == 0)
            {
                Dizer("Aperte Enter para fechar.");
                Console.ReadLine();
            }

            return codigo;
        }

        private static int Executar(string[] argumentos)
        {
            Dizer("Extrator do GTA Acessível. Ele tira o " + ArquivoProcurado + " dos arquivos do jogo, sem mudar nada no jogo.");

            string pastaDoJogo = AcharPastaDoJogo(argumentos);
            if (pastaDoJogo == null)
            {
                Dizer("Não achei o GTA5.exe. Rode o extrator de dentro da pasta do GTA V, ou passe a pasta do jogo entre aspas depois do nome do programa.");
                return 2;
            }

            Dizer("Pasta do jogo: " + pastaDoJogo);

            string exe = Path.Combine(pastaDoJogo, "GTA5.exe");
            Dizer("Lendo o GTA5.exe pra achar as chaves dos arquivos. Isso leva de alguns segundos a alguns minutos.");
            byte[] bytesDoExe = File.ReadAllBytes(exe);
            ChavesDoJogo chaves = ChavesDoJogo.Procurar(bytesDoExe, Dizer);
            bytesDoExe = null;

            Dizer("Chave AES: " + (chaves.ChaveAes != null ? "achei." : "não achei."));
            Dizer("Chaves NG: " + (chaves.TemNg ? "achei." : "não achei."));
            if (chaves.ChaveAes == null && !chaves.TemNg)
            {
                Dizer("Sem as chaves não dá pra abrir os arquivos do jogo. Isso pode ser a versão Enhanced, que o mod não suporta, ou uma versão nova do GTA5.exe. Mande o arquivo extrator-log.txt pro Claude.");
                return 3;
            }

            string pastaDeSaida = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "extraidos");
            int salvos = 0;

            foreach (string relativo in ArquivosRpf)
            {
                string caminhoRpf = Path.Combine(pastaDoJogo, relativo);
                if (!File.Exists(caminhoRpf))
                {
                    Registro.Add("Não existe: " + caminhoRpf);
                    continue;
                }

                Dizer("Procurando em " + relativo + ".");
                int pulados = 0;
                using (var fluxo = new FileStream(caminhoRpf, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    ArquivoRpf rpf;
                    try
                    {
                        rpf = ArquivoRpf.Abrir(fluxo, 0, Path.GetFileName(caminhoRpf), (uint)fluxo.Length, relativo, chaves);
                    }
                    catch (Exception ex)
                    {
                        Dizer("Não consegui abrir " + relativo + ": " + ex.Message);
                        Registro.Add(ex.ToString());
                        continue;
                    }

                    foreach (var achado in rpf.Procurar(ArquivoProcurado, aviso => { pulados++; Registro.Add(aviso); }))
                    {
                        Directory.CreateDirectory(pastaDeSaida);
                        string destino = Path.Combine(pastaDeSaida, NomeDeSaida(achado.Key, salvos));
                        File.WriteAllBytes(destino, achado.Value);
                        salvos++;
                        Dizer("Achei " + achado.Key + ". Salvei como " + Path.GetFileName(destino) + ".");
                        Registro.Add("Salvo: " + achado.Key + " -> " + destino + " (" + achado.Value.Length + " bytes)");
                    }
                }

                if (pulados > 0)
                    Dizer("Em " + relativo + ", " + pulados + " arquivos internos não abriram. Os detalhes ficam no extrator-log.txt.");

                // O primeiro .rpf que tem o arquivo já basta: é a versão mais nova.
                if (salvos > 0)
                    break;
            }

            if (salvos == 0)
            {
                Dizer("Não achei o " + ArquivoProcurado + ". Mande o arquivo extrator-log.txt pro Claude.");
                return 4;
            }

            Dizer("Pronto. " + salvos + (salvos == 1 ? " arquivo salvo" : " arquivos salvos") + " na pasta " + pastaDeSaida + ". Mande pro Claude o arquivo que começa com " + Path.GetFileNameWithoutExtension(ArquivoProcurado) + ".");
            return 0;
        }

        private static string AcharPastaDoJogo(string[] argumentos)
        {
            var candidatas = new List<string>();
            if (argumentos.Length > 0)
                candidatas.Add(argumentos[0].Trim().Trim('"'));

            candidatas.Add(Environment.CurrentDirectory);
            candidatas.Add(AppDomain.CurrentDomain.BaseDirectory);

            string programas = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programas86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            candidatas.Add(Path.Combine(programas86, "Steam", "steamapps", "common", "Grand Theft Auto V"));
            candidatas.Add(Path.Combine(programas, "Epic Games", "GTAV"));
            candidatas.Add(Path.Combine(programas, "Rockstar Games", "Grand Theft Auto V"));

            foreach (string pasta in candidatas)
            {
                try
                {
                    if (!string.IsNullOrEmpty(pasta) && File.Exists(Path.Combine(pasta, "GTA5.exe")))
                        return Path.GetFullPath(pasta);
                }
                catch
                {
                    // Caminho inválido: tenta o próximo.
                }
            }

            return null;
        }

        /// <summary>"update.rpf\common\data\ui\pausemenu.xml" vira "pausemenu-1.xml" e por aí vai.</summary>
        private static string NomeDeSaida(string caminhoNoJogo, int jaSalvos)
        {
            string nome = Path.GetFileNameWithoutExtension(ArquivoProcurado);
            string extensao = Path.GetExtension(ArquivoProcurado);
            return jaSalvos == 0 ? nome + extensao : nome + "-" + (jaSalvos + 1) + extensao;
        }

        private static void Dizer(string texto)
        {
            Console.WriteLine(texto);
            Registro.Add(texto);
        }

        private static void SalvarRegistro()
        {
            try
            {
                File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "extrator-log.txt"), Registro);
            }
            catch
            {
                // Sem log não impede nada.
            }
        }
    }
}

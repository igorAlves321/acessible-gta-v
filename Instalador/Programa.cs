using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace GtaAcessivel.Instalador
{
    /// <summary>
    /// Instala o GTA Acessível na pasta do GTA V. Tudo o que ele diz sai como
    /// linha de texto simples no console, pro leitor de tela ler na hora.
    ///
    /// Uso: abrir o InstaladorGtaAcessivel.exe. Também aceita a pasta do jogo
    /// como argumento, e "--sem-atalho", "--sem-requisitos" e "--sem-pausa" pra testes.
    /// </summary>
    internal static class Programa
    {
        private const string Iniciador = "IniciadorGtaAcessivel.exe";

        private static bool _semPausa;

        private static int Main(string[] argumentos)
        {
            // Acentos certos no console, pro leitor de tela ler direito.
            Console.OutputEncoding = Encoding.UTF8;
            _semPausa = argumentos.Contains("--sem-pausa");
            bool semAtalho = argumentos.Contains("--sem-atalho");
            bool semRequisitos = argumentos.Contains("--sem-requisitos");
            string pastaPedida = argumentos.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));

            int codigo;
            try
            {
                codigo = Instalar(pastaPedida, semAtalho, semRequisitos);
            }
            catch (Exception ex)
            {
                Dizer("Erro inesperado, nada mais foi instalado: " + ex.Message);
                codigo = 1;
            }

            Fechar();
            return codigo;
        }

        private static int Instalar(string pastaPedida, bool semAtalho, bool semRequisitos)
        {
            string versao = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            Dizer("Instalador do GTA Acessível, versão " + versao + ".");

            List<string> arquivos = ArquivosDoMod.Lista();
            if (arquivos.Count == 0)
            {
                Dizer("Este instalador veio sem os arquivos do mod. Baixe ele de novo.");
                return 1;
            }

            string pasta = EscolherPasta(pastaPedida);
            if (pasta == null)
                return 1;

            Dizer("Instalando em " + pasta + ".");
            List<string> falhas = CopiarTudo(arquivos, pasta);
            if (falhas.Count > 0)
            {
                Dizer(falhas.Count + " de " + arquivos.Count + " arquivos não foram copiados:");
                falhas.ForEach(Dizer);
                return 1;
            }

            Dizer(arquivos.Count + " arquivos copiados.");
            if (!ArquivosDoMod.TemOTolk(arquivos))
                Dizer("Atenção: este instalador veio sem o Tolk.dll. Sem ele, o mod não fala. Coloque o Tolk.dll e o nvdaControllerClient64.dll na pasta do jogo.");

            if (!semAtalho)
                CriarAtalho(pasta);

            bool requisitosProntos = semRequisitos || InstalarRequisitos(pasta);
            if (!requisitosProntos)
            {
                Dizer("O mod está instalado, mas não vai rodar até o que faltou acima ser instalado. "
                    + "Dá pra rodar este instalador de novo depois: ele só instala o que falta.");
                return 1;
            }

            Dizer("Pronto. Deixe o NumLock ligado, abra o jogo pelo atalho GTA Acessível na área de trabalho "
                + "e escolha o modo história. Não entre no GTA Online com o mod instalado.");
            return 0;
        }

        /// <summary>A pasta dada, a achada sozinha, ou a digitada. Null se não houver uma com o GTA V Legacy.</summary>
        private static string EscolherPasta(string pastaPedida)
        {
            string pasta = pastaPedida != null ? PastaDoJogo.Limpar(pastaPedida) : PastaDoJogo.Achar();
            if (pasta != null && PastaDoJogo.EhDoLegacy(pasta))
            {
                Dizer("Achei o GTA V.");
                return pasta;
            }

            if (pasta != null && PastaDoJogo.EhSoDoEnhanced(pasta))
                return RecusarEnhanced();

            if (PastaDoJogo.Candidatas().Any(PastaDoJogo.EhSoDoEnhanced))
                return RecusarEnhanced();

            return PedirPasta();
        }

        private static string RecusarEnhanced()
        {
            Dizer("Achei só o GTA V Enhanced. O mod só funciona no GTA V Legacy, porque o Script Hook V não roda no Enhanced. Nada foi instalado.");
            return null;
        }

        /// <summary>Pergunta até receber uma pasta com o GTA5.exe, ou uma linha vazia pra desistir.</summary>
        private static string PedirPasta()
        {
            Dizer("Não achei o GTA V sozinho.");
            while (true)
            {
                Dizer("Digite ou cole a pasta do GTA V, a que tem o GTA5.exe, e aperte Enter. Pra sair sem instalar, só aperte Enter.");
                string pasta = PastaDoJogo.Limpar(Console.ReadLine());
                if (pasta.Length == 0)
                {
                    Dizer("Nada foi instalado.");
                    return null;
                }

                if (PastaDoJogo.EhDoLegacy(pasta))
                    return pasta;

                Dizer(PastaDoJogo.EhSoDoEnhanced(pasta)
                    ? "Essa pasta é do GTA V Enhanced, que o mod não suporta."
                    : "Essa pasta não tem o GTA5.exe.");
            }
        }

        /// <summary>Copia todos e devolve uma linha pra cada arquivo que falhou.</summary>
        private static List<string> CopiarTudo(List<string> arquivos, string pasta)
        {
            var falhas = new List<string>();
            foreach (string arquivo in arquivos)
            {
                string motivo = ArquivosDoMod.Copiar(arquivo, pasta);
                if (motivo != null)
                    falhas.Add(arquivo + ": " + motivo);
            }
            return falhas;
        }

        private static void CriarAtalho(string pasta)
        {
            string motivo = Atalho.CriarNaAreaDeTrabalho(Path.Combine(pasta, Iniciador));
            Dizer(motivo == null
                ? "Criei o atalho GTA Acessível na área de trabalho."
                : "Não deu pra criar o atalho na área de trabalho (" + motivo + "). Abra o jogo pelo " + Iniciador + ", na pasta do GTA V.");
        }

        /// <summary>Instala o que falta do Script Hook V e do .NET dele. Devolve se os dois ficaram no lugar.</summary>
        private static bool InstalarRequisitos(string pasta)
        {
            bool tudoCerto = true;
            if (Requisitos.TemShvdn(pasta))
                Dizer("O Script Hook V .NET já está instalado.");
            else
            {
                string motivo = InstalarShvdn(pasta);
                if (motivo == null)
                    Dizer("Script Hook V .NET instalado.");
                else
                {
                    Dizer("Não deu pra instalar o Script Hook V .NET: " + motivo);
                    Dizer("Baixe o zip mais novo em " + Requisitos.SiteDoShvdn + " e copie o que tem nele pra pasta do jogo.");
                    tudoCerto = false;
                }
            }

            return InstalarScriptHook(pasta) && tudoCerto;
        }

        /// <summary>Instala o Script Hook V se falta, ou troca se o do jogo é mais antigo que o daqui.</summary>
        private static bool InstalarScriptHook(string pasta)
        {
            bool jaTem = Requisitos.TemScriptHook(pasta);
            if (jaTem && !(ScriptHookEmbutido.Existe && ScriptHookEmbutido.EhMaisNovoQueO(pasta)))
            {
                Dizer("O Script Hook V já está instalado.");
                return true;
            }

            string motivo = ScriptHookEmbutido.Existe
                ? ScriptHookEmbutido.Instalar(pasta)
                : "este instalador veio sem ele.";
            if (motivo == null)
            {
                Dizer(jaTem ? "Script Hook V atualizado." : "Script Hook V instalado.");
                return true;
            }

            Dizer("O Script Hook V não foi instalado: " + motivo);
            Dizer("Ele também está em " + Requisitos.SiteDoScriptHook + ": copie o ScriptHookV.dll e o dinput8.dll, da pasta bin do zip, pra pasta do jogo.");
            return false;
        }

        /// <summary>O que vem dentro do instalador; a internet só entra se ele foi montado sem.</summary>
        private static string InstalarShvdn(string pasta)
        {
            if (ShvdnEmbutido.Existe)
                return ShvdnEmbutido.Instalar(pasta);

            Dizer("Baixando e instalando o Script Hook V .NET. Pode levar um minuto.");
            return ShvdnDaInternet.Instalar(pasta);
        }

        private static void Dizer(string texto) => Console.WriteLine(texto);

        private static void Fechar()
        {
            if (_semPausa)
                return;
            Dizer("Aperte Enter pra fechar.");
            Console.ReadLine();
        }
    }
}

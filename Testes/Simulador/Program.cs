using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GtaAcessivel;

namespace Simulador
{
    /// <summary>
    /// Roda as missões em sequência, com o mod de verdade e o jogador simulado, e
    /// grava um diário por missão e um resumo em Testes/Simulador/saida (ou na pasta dada).
    /// Termina com 1 se alguma missão não foi cumprida inteira ou se o mod gravou erro no log.
    /// Uso: dotnet run --project Testes/Simulador [-- pasta-de-saida]
    /// </summary>
    public static class Program
    {
        private const int LimiteDaMissaoMs = 40 * 60 * 1000;

        public static int Main(string[] args)
        {
            string saida = args.Length > 0 ? args[0] : Path.Combine(AcharRaizDosTestes(), "Simulador", "saida");
            Directory.CreateDirectory(saida);
            ApagarConfiguracaoAntiga();

            Api.Ligar();
            var missoes = new List<Missao> { new Prologo(), new FranklinELamar(), new Repossession() };
            var resumo = new StringBuilder();
            resumo.AppendLine("# Resumo da simulação").AppendLine();
            resumo.AppendLine("Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.").AppendLine();

            ModPrincipal mod = null;
            Diario diario = null;
            JogadorCego jogador = null;
            Ouvido.AoOuvir += o => { diario?.Mod(o); jogador?.Ouviu(o); };

            var problemas = new List<string>();
            int n = 0;
            int esperaMs = 0;
            foreach (Missao missao in missoes)
            {
                n++;
                var mundo = new Mundo();
                missao.Montar();
                diario = new Diario();
                diario.Titulo(missao.Nome, missao.Simplificacoes);
                mundo.AoAcontecer += fato => diario.Jogo(fato);

                // O mod carrega uma vez, como no jogo, e segue ligado entre as missões.
                if (mod == null)
                {
                    mod = new ModPrincipal();
                    for (int i = 0; i < 90; i++) Frame(mod, mundo, null, null);
                }

                jogador = new JogadorCego(mundo, mod, diario);
                var roteiro = new Roteiro(mundo, missao, diario);
                int inicio = Tempo.Agora;
                int ouvidasAntes = Ouvido.Tudo.Count;
                roteiro.Comecar();
                while (!roteiro.Acabou && Tempo.Agora - inicio < LimiteDaMissaoMs)
                    Frame(mod, mundo, roteiro, jogador);

                // Um tempo pro mod falar o fim da missão.
                for (int i = 0; i < 150; i++) Frame(mod, mundo, null, jogador);
                mundo.MusicaDeConclusao = false;
                for (int i = 0; i < 30; i++) Frame(mod, mundo, null, jogador);

                diario.MarcarCortadas(Ouvido.Tudo.Skip(ouvidasAntes));
                string arquivo = Path.Combine(saida, $"{n}-{Arquivo(missao.Nome)}.md");
                diario.Salvar(arquivo);
                Resumir(resumo, missao, roteiro, Tempo.Agora - inicio, mundo, diario, Path.GetFileName(arquivo));
                Console.WriteLine($"{missao.Nome}: {(roteiro.Concluida ? "chegou ao fim" : "não chegou ao fim")} em {(Tempo.Agora - inicio) / 60000.0:0.0} min de jogo.");
                problemas.AddRange(ProblemasDaMissao(missao, roteiro));
                problemas.AddRange(mundo.Velocidade.Problemas.Select(p => missao.Nome + ": " + p));
                esperaMs += mundo.Velocidade.DevagarMs;
            }

            mod?.DispararAbortado();
            if (esperaMs == 0)
                problemas.Add("nenhuma cena esperou a audiodescrição.");
            Lacunas(resumo);
            List<string> erros = ErrosDoLog();
            ErrosNoResumo(resumo, erros);
            problemas.AddRange(erros.Select(e => "Erro no log do mod: " + e));
            File.WriteAllText(Path.Combine(saida, "0-resumo.md"), resumo.ToString());
            Console.WriteLine("Diários em " + saida);
            return Veredito(problemas);
        }

        /// <summary>
        /// Uma etapa travada é pulada pra missão seguir, e a missão chega ao fim mesmo assim:
        /// por isso olha cada etapa, e não só se a missão acabou.
        /// </summary>
        private static IEnumerable<string> ProblemasDaMissao(Missao missao, Roteiro roteiro)
        {
            foreach (ResultadoDaEtapa r in roteiro.Resultados.Where(r => r.Fim != FimDaEtapa.Cumprida))
                yield return $"{missao.Nome}: a etapa \"{r.Nome}\" {(r.Fim == FimDaEtapa.Travou ? "travou" : "não terminou")}.";
            if (!roteiro.Concluida)
                yield return $"{missao.Nome}: a missão não chegou ao fim.";
        }

        /// <summary>Diz os problemas no console e devolve o código de saída, que é o que o build do GitHub olha.</summary>
        private static int Veredito(List<string> problemas)
        {
            if (problemas.Count == 0)
            {
                Console.WriteLine("Tudo certo: todas as etapas cumpridas e nenhum erro no log do mod.");
                return 0;
            }

            Console.WriteLine($"Falhou. Problemas: {problemas.Count}.");
            foreach (string problema in problemas) Console.WriteLine("- " + problema);
            return 1;
        }

        private static void Frame(ModPrincipal mod, Mundo mundo, Roteiro roteiro, JogadorCego jogador)
        {
            jogador?.Passo();
            if (roteiro?.JogoParadoNaFalha != true)
                mod.DispararTick();
            mundo.Passo();
            roteiro?.Passo();
            mundo.FimDoFrame();
            Tempo.Andar(Tempo.Frame);
        }

        private static void Resumir(StringBuilder s, Missao missao, Roteiro roteiro, int ms, Mundo mundo, Diario diario, string arquivo)
        {
            s.AppendLine($"## {missao.Nome}").AppendLine();
            s.AppendLine($"- **Resultado:** {(roteiro.Concluida ? "chegou ao fim" : "não chegou ao fim")}, em {ms / 60000.0:0.0} min de jogo. Diário: [{arquivo}]({arquivo}).");
            s.AppendLine($"- **Falas do mod:** {diario.Falas}, {diario.FalasCortadas} cortadas por outra fala. **Tiros:** {mundo.Tiros}, {mundo.Acertos} acertos.");
            foreach (ResultadoDaEtapa r in roteiro.Resultados)
            {
                string fim = r.Fim == FimDaEtapa.Cumprida ? "ok" : r.Fim == FimDaEtapa.Travou ? "**travou**" : "não terminou";
                string falhas = r.Falhas > 0 ? $", {r.Falhas} falha(s) ({string.Join("; ", r.Motivos.Distinct())})" : "";
                s.AppendLine($"  - {r.Nome}: {fim}, {r.DuracaoMs / 1000.0:0} s{falhas}{(r.Observacao != null ? ", " + r.Observacao : "")}");
            }
            s.AppendLine();
        }

        /// <summary>O que o mod usou e o mundo falso não imita: onde o teste não diz nada.</summary>
        private static void Lacunas(StringBuilder s)
        {
            s.AppendLine("## O que o mod pediu e o jogo de mentira não imita").AppendLine();
            s.AppendLine("Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.").AppendLine();
            foreach (var kv in __Stub.SemImitacao.OrderByDescending(k => k.Value).Take(60))
                s.AppendLine($"- `{kv.Key}`: {kv.Value}x");
            foreach (var kv in Nativas.SemImitacao.OrderByDescending(k => k.Value))
                s.AppendLine($"- native `{kv.Key}`: {kv.Value}x");
            s.AppendLine();
        }

        private static List<string> ErrosDoLog()
        {
            string log = Caminhos.ArquivoDeLog;
            if (!File.Exists(log))
                return new List<string> { "o mod não gravou log nenhum." };

            return File.ReadAllLines(log)
                .Where(l => l.Contains("] ERRO") || l.Contains("Exception"))
                .Select(l => l.Trim()).Distinct().Take(40).ToList();
        }

        private static void ErrosNoResumo(StringBuilder s, List<string> erros)
        {
            s.AppendLine("## Erros que o mod gravou no log").AppendLine();
            if (erros.Count == 0) s.AppendLine("Nenhum.");
            foreach (string e in erros) s.AppendLine("- " + e);
        }

        private static string Arquivo(string nome) =>
            new string(nome.ToLowerInvariant().Split('(')[0].Trim().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Replace("--", "-");

        private static void ApagarConfiguracaoAntiga()
        {
            foreach (string f in new[] { Caminhos.ArquivoDeConfiguracao, Caminhos.ArquivoDeLog })
                if (File.Exists(f)) File.Delete(f);
        }

        private static string AcharRaizDosTestes()
        {
            string d = AppContext.BaseDirectory;
            while (d != null && !Directory.Exists(Path.Combine(d, "Testes", "Simulador")))
                d = Path.GetDirectoryName(d);
            return d == null ? Directory.GetCurrentDirectory() : Path.Combine(d, "Testes");
        }
    }
}

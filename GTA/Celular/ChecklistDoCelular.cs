using System;

namespace GtaAcessivel
{
    /// <summary>A checklist: missões abertas, e o progresso por assunto.</summary>
    internal sealed class ChecklistDoCelular : ListaDoCelular
    {
        private const int MissoesAbertas = 97253;
        private const int TotalDeMissoesAbertas = 97462;
        private const int OrdemDoProgresso = 21645;
        private const int TamanhoDaChave = 4;

        private const int LinhaDasMissoesAbertas = 0;
        private const int LinhaDoProgresso = 1;

        // Fora destas situações (quase toda missão), o jogo troca a lista por um aviso só.
        private static readonly int[] MostraMissoes = { 5, 15, 17 };
        private const string ChaveDoAvisoEmMissao = "CELL_229";

        private static readonly string[] Inicio = { "CELL_3301", "CELL_3302" };
        private static readonly string[] Progresso = { "CELL_3001", "CELL_3008", "CELL_3004", "CELL_3005", "CELL_3007" };

        // A ordem das chaves já é conferida pela versão do jogo.
        public override bool DaPraLer => true;

        public override string Linha(int linha) => NaLista(Inicio, linha);

        public override string LinhaDeDentro(int linhaDeFora, int linha)
        {
            if (linhaDeFora == LinhaDoProgresso)
            {
                bool naOrdemNormal = MemoriaDoCelular.Global(OrdemDoProgresso).Inteiro() == 0;
                return naOrdemNormal ? NaLista(Progresso, linha) : null;
            }

            if (linhaDeFora != LinhaDasMissoesAbertas)
                return null;

            if (Array.IndexOf(MostraMissoes, MemoriaDoCelular.OQueOJogadorFaz) < 0)
                return TextoDoJogo.DaChave(ChaveDoAvisoEmMissao);

            int total = MemoriaDoCelular.Global(TotalDeMissoesAbertas).Inteiro();
            if (total == 0)
                return Texto.De("Nenhuma missão aberta");
            return linha < total
                ? TextoDoJogo.DaChave(MemoriaDoCelular.Global(MissoesAbertas).GetArrayItem(linha, TamanhoDaChave).Texto())
                : null;
        }

        public override string ConteudoDeDentro(int linhaDeFora, int linha)
        {
            return linhaDeFora == LinhaDoProgresso
                ? Texto.De("Os números deste assunto eu não consigo ler. Esc volta.")
                : null;
        }

        private static string NaLista(string[] chaves, int linha) =>
            linha < chaves.Length ? TextoDoJogo.DaChave(chaves[linha]) : null;
    }
}

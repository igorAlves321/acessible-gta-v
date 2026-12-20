using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum Ladeira
    {
        Plano,
        Subida,
        SubidaIngreme,
        Descida,
        DescidaIngreme,
    }

    /// <summary>
    /// Mede a inclinação do chão no rumo em que o jogador anda, comparando o chão
    /// um pouco à frente com o chão um pouco atrás.
    /// </summary>
    internal static class MedidorDeLadeira
    {
        /// <summary>Metros pra frente e pra trás. Curto pra seguir a rua, longo o bastante pra meio-fio não contar.</summary>
        private const float MeiaBase = 2f;

        /// <summary>A busca do chão começa acima dos pés, pra achar o chão que sobe à frente.</summary>
        private const float BuscaAcimaDosPes = 2f;

        private const float GrausDeSubida = 10f;
        private const float GrausDeIngreme = 22f;

        /// <summary>Mais inclinado que isso não se anda: é degrau, muro ou toldo achado no lugar do chão.</summary>
        private const float GrausQueNaoSaoChao = 50f;

        private const double GrausPorRadiano = 180.0 / Math.PI;

        /// <summary>False se o jogo não achou o chão nos dois pontos, ou se a diferença não é de ladeira.</summary>
        public static bool TentarMedir(Ped quem, Vector3 direcao, out Ladeira ladeira)
        {
            ladeira = Ladeira.Plano;
            float pes = Corpo.AlturaDosPes(quem);
            Vector3 centro = quem.Position;

            if (!ChaoEm(centro + direcao * MeiaBase, pes, out float frente)
                || !ChaoEm(centro - direcao * MeiaBase, pes, out float tras))
                return false;

            float graus = (float)(Math.Atan2(frente - tras, MeiaBase * 2f) * GrausPorRadiano);
            if (Math.Abs(graus) > GrausQueNaoSaoChao)
                return false;

            ladeira = Classificar(graus);
            return true;
        }

        private static bool ChaoEm(Vector3 ponto, float pes, out float altura)
        {
            return Terreno.TentarChao(new Vector3(ponto.X, ponto.Y, pes + BuscaAcimaDosPes), out altura);
        }

        private static Ladeira Classificar(float graus)
        {
            float tamanho = Math.Abs(graus);
            if (tamanho < GrausDeSubida)
                return Ladeira.Plano;

            bool ingreme = tamanho >= GrausDeIngreme;
            if (graus > 0f)
                return ingreme ? Ladeira.SubidaIngreme : Ladeira.Subida;
            return ingreme ? Ladeira.DescidaIngreme : Ladeira.Descida;
        }

        public static string Descrever(Ladeira ladeira)
        {
            switch (ladeira)
            {
                case Ladeira.Subida: return Texto.De("Subida.");
                case Ladeira.SubidaIngreme: return Texto.De("Subida íngreme.");
                case Ladeira.Descida: return Texto.De("Descida.");
                case Ladeira.DescidaIngreme: return Texto.De("Descida íngreme.");
                default: return Texto.De("Chão plano.");
            }
        }
    }
}

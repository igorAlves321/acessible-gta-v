using System;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum PerigoDoChao
    {
        Nenhum,
        Agua,
    }

    /// <summary>O que a leitura do chão achou no caminho do carro, e a quantos metros.</summary>
    internal struct PerigoNoCaminho
    {
        public PerigoDoChao Tipo;

        /// <summary>Metros de caminho, do para-choque até o perigo.</summary>
        public float Distancia;

        public static PerigoNoCaminho Nenhum => new PerigoNoCaminho { Tipo = PerigoDoChao.Nenhum };
    }

    /// <summary>
    /// Anda pelo caminho que o carro vai fazer, em passos, lendo o chão de cada
    /// passo a partir do chão do anterior. O caminho é um arco: segue a curva que
    /// o carro já está fazendo, pra uma estrada de serra com o mar do lado de fora
    /// da curva não parecer água à frente. Cada passo parte do chão do anterior,
    /// então ponte, píer e viaduto são o chão do caminho, e não o que está embaixo.
    /// Só pergunta ao jogo; quem decide o que fazer é o DirecaoChao.
    /// </summary>
    internal static class ChaoNoCaminho
    {
        /// <summary>Quantos passos no máximo, pra leitura caber num tick.</summary>
        private const int PassosMaximos = 24;
        private const float PassoMinimo = 1.5f;
        private const float PassoMaximo = 4f;

        /// <summary>
        /// A busca do chão começa esta altura acima do passo anterior, no mínimo.
        /// Abaixo de um viaduto (uns 5 m de vão), pra não achar o chão lá de cima.
        /// </summary>
        private const float AlturaDaBusca = 2.5f;

        /// <summary>Subida mais íngreme que isso (uns 45 graus) é muro ou barranco: o carro não passa dali.</summary>
        private const float SubidaPorMetroQueBloqueia = 1f;

        /// <summary>Com essa água por cima do chão, em metros, o carro já começa a boiar ou afogar o motor.</summary>
        private const float ProfundidadeQueImporta = 0.5f;

        /// <summary>Água mais alta que isso acima das rodas é mar por cima de túnel, não água à frente.</summary>
        private const float AguaAcimaDasRodas = 1.5f;

        /// <param name="partida">O meio do para-choque do lado em que o carro anda, na altura das rodas.</param>
        /// <param name="rumo">Heading do GTA pra onde o carro anda (de ré, o contrário da frente).</param>
        /// <param name="curva">Graus de rumo por metro andado. Positivo = virando pra esquerda, como o Heading.</param>
        /// <param name="alcance">Até onde olhar, em metros de caminho.</param>
        public static PerigoNoCaminho Olhar(Vector3 partida, float rumo, float curva, float alcance)
        {
            float passo = Numeros.Limitar(alcance / PassosMaximos, PassoMinimo, PassoMaximo);
            float alturaDasRodas = partida.Z;
            Vector3 aqui = partida;

            for (float andado = passo; andado <= alcance + 0.01f; andado += passo)
            {
                // O rumo do meio do passo: assim o arco não fica sempre por dentro da curva.
                Vector3 direcao = Geometria.DirecaoDoHeading(rumo + curva * (andado - passo / 2f));
                Vector3 proximo = aqui + direcao * passo;

                float busca = aqui.Z + Math.Max(AlturaDaBusca, passo * SubidaPorMetroQueBloqueia);
                if (!Terreno.TentarChao(new Vector3(proximo.X, proximo.Y, busca), out float chao))
                    return PerigoNoCaminho.Nenhum; // o jogo não carregou o chão de lá: não dá pra dizer nada

                proximo.Z = chao;
                if (TemAguaFunda(proximo, alturaDasRodas))
                    return new PerigoNoCaminho { Tipo = PerigoDoChao.Agua, Distancia = andado };

                if (chao - aqui.Z > passo * SubidaPorMetroQueBloqueia)
                    return PerigoNoCaminho.Nenhum;

                aqui = proximo;
            }

            return PerigoNoCaminho.Nenhum;
        }

        private static bool TemAguaFunda(Vector3 chao, float alturaDasRodas)
        {
            if (!Agua.TentarNivelSemOndas(chao, out float superficie))
                return false;

            return superficie - chao.Z >= ProfundidadeQueImporta
                && superficie <= alturaDasRodas + AguaAcimaDasRodas;
        }
    }
}

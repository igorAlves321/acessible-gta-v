using System;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum PerigoDoChao
    {
        Nenhum,
        Agua,

        /// <summary>O chão some de uma vez, ou desce íngreme demais pra ser rampa: barranco, beira de viaduto, penhasco.</summary>
        Queda,
    }

    /// <summary>O que a leitura do chão achou no caminho do carro, e a quantos metros.</summary>
    internal struct PerigoNoCaminho
    {
        public PerigoDoChao Tipo;

        /// <summary>Metros de caminho, do para-choque até o perigo.</summary>
        public float Distancia;

        /// <summary>Queda: metros do chão de antes até o fundo (ou até a água, se cair nela).</summary>
        public float Altura;

        public static PerigoNoCaminho Nenhum => new PerigoNoCaminho { Tipo = PerigoDoChao.Nenhum };
    }

    /// <summary>
    /// Anda pelo caminho que o carro vai fazer, em passos, lendo o chão de cada
    /// passo a partir do chão do anterior. O caminho é um arco: segue a curva que
    /// o carro já está fazendo, pra uma estrada de serra com o mar do lado de fora
    /// da curva não parecer água à frente. Cada passo parte do chão do anterior,
    /// então ponte, píer e viaduto são o chão do caminho, e não o que está embaixo.
    /// Rampa e ladeira são só diferenças pequenas entre passos; queda é um passo
    /// que desce muito de uma vez.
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

        /// <summary>Descer menos que isso num passo é meio-fio, valeta ou rampa de garagem.</summary>
        private const float QuedaMinima = 2f;

        /// <summary>Descer mais que isso por metro (uns 40 graus) não é rua nem rampa: o carro cai.</summary>
        private const float DescidaPorMetroQueEhQueda = 0.85f;

        /// <summary>Com essa água por cima do chão, em metros, o carro já começa a boiar ou afogar o motor.</summary>
        private const float ProfundidadeQueImporta = 0.5f;

        /// <summary>Água mais alta que isso acima das rodas é mar por cima de túnel, não água à frente.</summary>
        private const float AguaAcimaDasRodas = 1.5f;

        /// <param name="partida">O meio do para-choque do lado em que o carro anda, na altura das rodas.</param>
        /// <param name="procurarAgua">Água funda conta como perigo.</param>
        /// <param name="procurarQueda">Queda e barranco contam como perigo.</param>
        /// <param name="rumo">Heading do GTA pra onde o carro anda (de ré, o contrário da frente).</param>
        /// <param name="curva">Graus de rumo por metro andado. Positivo = virando pra esquerda, como o Heading.</param>
        /// <param name="alcance">Até onde olhar, em metros de caminho.</param>
        public static PerigoNoCaminho Olhar(Vector3 partida, float rumo, float curva, float alcance,
            bool procurarAgua, bool procurarQueda)
        {
            float passo = Numeros.Limitar(alcance / PassosMaximos, PassoMinimo, PassoMaximo);
            float degrauDeQueda = Math.Max(QuedaMinima, passo * DescidaPorMetroQueEhQueda);
            float alturaDasRodas = partida.Z;

            // O caminho parte do chão debaixo do para-choque: com o carro pulando um quebra-molas, as rodas estão no ar.
            if (!Terreno.TentarChao(new Vector3(partida.X, partida.Y, partida.Z + AlturaDaBusca), out float chaoDaPartida))
                return PerigoNoCaminho.Nenhum;
            Vector3 aqui = new Vector3(partida.X, partida.Y, chaoDaPartida);

            int passos = Math.Max(1, (int)Math.Round(alcance / passo));
            for (int i = 1; i <= passos; i++)
            {
                float andado = i * passo;

                // O rumo do meio do passo: assim o arco não fica sempre por dentro da curva.
                Vector3 direcao = Geometria.DirecaoDoHeading(rumo + curva * (andado - passo / 2f));
                Vector3 proximo = aqui + direcao * passo;

                float busca = aqui.Z + Math.Max(AlturaDaBusca, passo * SubidaPorMetroQueBloqueia);
                if (!Terreno.TentarChao(new Vector3(proximo.X, proximo.Y, busca), out float chao))
                    return PerigoNoCaminho.Nenhum; // o jogo não carregou o chão de lá: não dá pra dizer nada

                proximo.Z = chao;
                PerigoDoChao perigo = Avaliar(aqui.Z, proximo, alturaDasRodas, degrauDeQueda,
                    procurarAgua, procurarQueda, out float altura);
                if (perigo != PerigoDoChao.Nenhum)
                    return new PerigoNoCaminho { Tipo = perigo, Distancia = andado, Altura = altura };

                if (chao - aqui.Z > passo * SubidaPorMetroQueBloqueia)
                    return PerigoNoCaminho.Nenhum;

                aqui = proximo;
            }

            return PerigoNoCaminho.Nenhum;
        }

        /// <summary>
        /// Cair na água de cima de um barranco é queda; entrar nela pela praia ou
        /// pela rampa de barco é água. Com o aviso de queda desligado, a queda na
        /// água ainda é avisada como água.
        /// </summary>
        /// <param name="chaoDeAntes">A altura do chão no passo anterior.</param>
        private static PerigoDoChao Avaliar(float chaoDeAntes, Vector3 chao, float alturaDasRodas, float degrauDeQueda,
            bool procurarAgua, bool procurarQueda, out float altura)
        {
            bool agua = TemAguaFunda(chao, alturaDasRodas, out float superficie);
            altura = chaoDeAntes - (agua ? superficie : chao.Z);
            if (procurarQueda && altura >= degrauDeQueda)
                return PerigoDoChao.Queda;
            return procurarAgua && agua ? PerigoDoChao.Agua : PerigoDoChao.Nenhum;
        }

        private static bool TemAguaFunda(Vector3 chao, float alturaDasRodas, out float superficie)
        {
            if (!Agua.TentarNivelSemOndas(chao, out superficie))
                return false;

            return superficie - chao.Z >= ProfundidadeQueImporta
                && superficie <= alturaDasRodas + AguaAcimaDasRodas;
        }
    }
}

using System;
using GTA;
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
    /// que desce muito de uma vez, saindo de um chão que não é rua. Um passo que
    /// sobe mais que um meio-fio (mureta, guarda-corpo, muro) encerra a leitura: o
    /// carro não passa dali, e o que está atrás dele não é caminho.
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

        /// <summary>
        /// A busca do chão sobe junto com uma ladeira de até uns 45 graus. Mais
        /// íngreme que isso, o passo nem é lido.
        /// </summary>
        private const float SubidaPorMetroDaBusca = 1f;

        /// <summary>
        /// Subir mais que isso num passo, em metros, é mais que um meio-fio: a
        /// mureta de um elevado, por exemplo. Contar o chão atrás dela daria uma
        /// queda falsa na beira de todo viaduto com curva.
        /// </summary>
        private const float SubidaQueEncerra = 0.5f;

        /// <summary>
        /// O arco não gira mais que isso, em graus: numa curva fechada, ele daria a
        /// volta e leria o chão ao lado do carro, ou atrás dele. Depois, segue reto.
        /// </summary>
        private const float GiroMaximo = 90f;

        /// <summary>A pergunta "isto é rua?" vai um pouco acima do asfalto, onde o carro anda.</summary>
        private const float AlturaDaPerguntaDeRua = 0.5f;

        /// <summary>Descer menos que isso num passo é meio-fio, valeta ou rampa de garagem.</summary>
        private const float QuedaMinima = 2f;

        /// <summary>Descer mais que isso por metro (uns 40 graus) não é rua nem rampa: o carro cai.</summary>
        private const float DescidaPorMetroQueEhQueda = 0.85f;

        /// <summary>Com essa água por cima do chão, em metros, o carro já começa a boiar ou afogar o motor.</summary>
        private const float ProfundidadeQueImporta = 0.5f;

        /// <summary>Água mais alta que isso acima das rodas é mar por cima de túnel, não água à frente.</summary>
        private const float AguaAcimaDasRodas = 1.5f;

        /// <param name="veiculo">O carro que anda, que o jogo ignora ao dizer se um ponto é rua.</param>
        /// <param name="partida">O meio do para-choque do lado em que o carro anda, na altura das rodas.</param>
        /// <param name="procurarAgua">Água funda conta como perigo.</param>
        /// <param name="procurarQueda">Queda e barranco contam como perigo.</param>
        /// <param name="rumo">Heading do GTA pra onde o carro anda (de ré, o contrário da frente).</param>
        /// <param name="curva">Graus de rumo por metro andado. Positivo = virando pra esquerda, como o Heading.</param>
        /// <param name="alcance">Até onde olhar, em metros de caminho.</param>
        public static PerigoNoCaminho Olhar(Vehicle veiculo, Vector3 partida, float rumo, float curva, float alcance,
            bool procurarAgua, bool procurarQueda)
        {
            float passo = Numeros.Limitar(alcance / PassosMaximos, PassoMinimo, PassoMaximo);
            float degrauDeQueda = Math.Max(QuedaMinima, passo * DescidaPorMetroQueEhQueda);
            float alturaDasRodas = partida.Z;

            // O caminho parte do chão debaixo do para-choque: com o carro pulando um quebra-molas, as rodas estão no ar.
            if (!Terreno.TentarChao(new Vector3(partida.X, partida.Y, partida.Z + AlturaDaBusca), out float chaoDaPartida))
                return PerigoNoCaminho.Nenhum;
            Vector3 aqui = new Vector3(partida.X, partida.Y, chaoDaPartida);

            // Nunca passa do alcance: do obstáculo que o freio vê pra lá, não é caminho.
            int passos = (int)Math.Floor(alcance / passo);
            for (int i = 1; i <= passos; i++)
            {
                float andado = i * passo;

                // O rumo do meio do passo: assim o arco não fica sempre por dentro da curva.
                float giro = Numeros.Limitar(curva * (andado - passo / 2f), -GiroMaximo, GiroMaximo);
                Vector3 direcao = Geometria.DirecaoDoHeading(rumo + giro);
                Vector3 proximo = aqui + direcao * passo;

                float busca = aqui.Z + Math.Max(AlturaDaBusca, passo * SubidaPorMetroDaBusca);
                if (!Terreno.TentarChao(new Vector3(proximo.X, proximo.Y, busca), out float chao))
                    return PerigoNoCaminho.Nenhum; // o jogo não carregou o chão de lá: não dá pra dizer nada

                if (chao - aqui.Z > SubidaQueEncerra)
                    return PerigoNoCaminho.Nenhum;

                proximo.Z = chao;
                bool podeCair = procurarQueda && !NaRua(aqui, veiculo);
                PerigoDoChao perigo = Avaliar(aqui.Z, proximo, alturaDasRodas, degrauDeQueda,
                    procurarAgua, podeCair, out float altura);
                if (perigo != PerigoDoChao.Nenhum)
                    return new PerigoNoCaminho { Tipo = perigo, Distancia = andado, Altura = altura };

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

        /// <summary>
        /// Saindo da rua, o carro ainda passa pelo acostamento, pela grama ou pela
        /// calçada antes de cair: uma queda logo depois do asfalto é o arco saindo
        /// da pista numa curva, e não o caminho de verdade.
        /// </summary>
        private static bool NaRua(Vector3 chao, Vehicle veiculo) =>
            LeitorDePista.PontoNaRua(new Vector3(chao.X, chao.Y, chao.Z + AlturaDaPerguntaDeRua), veiculo);

        private static bool TemAguaFunda(Vector3 chao, float alturaDasRodas, out float superficie)
        {
            if (!Agua.TentarNivelSemOndas(chao, out superficie))
                return false;

            return superficie - chao.Z >= ProfundidadeQueImporta
                && superficie <= alturaDasRodas + AguaAcimaDasRodas;
        }
    }
}

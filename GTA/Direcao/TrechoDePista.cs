using System;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Pra que lado o trânsito anda num trecho, em relação a quem dirige.</summary>
    public enum SentidoDaVia
    {
        /// <summary>As leituras do jogo não concordam: não dá pra avisar nem guiar.</summary>
        Desconhecido,
        AFavor,
        Contra,
    }

    /// <summary>
    /// Um pedaço reto de rua entre dois nós do jogo, virado pro lado em que o
    /// carro anda. Só faz contas: quem pergunta ao jogo é o LeitorDePista.
    ///
    /// "Lateral" é a distância até a linha do meio: positiva à direita, negativa
    /// à esquerda. O trânsito de San Andreas anda pela direita.
    /// </summary>
    public sealed class TrechoDePista
    {
        /// <summary>Largura comum de uma faixa no mapa do jogo, em metros.</summary>
        private const float LarguraPadraoDaFaixa = 5.5f;
        private const float LarguraMinimaDaFaixa = 2.5f;

        // Folgas pra decidir se um carro está neste trecho.
        private const float FolgaNasPontas = 5f;
        private const float FolgaNoLado = 1.5f;
        private const float DiferencaMaximaDeAltura = 4f; // pra não confundir viaduto com a rua de baixo
        /// <summary>Cosseno de uns 50 graus: mais torto que isso, o carro não anda neste trecho.</summary>
        public const float AlinhamentoMinimo = 0.64f;

        /// <summary>Espaço entre um carro parado na beira e a beira da pista, em metros.</summary>
        private const float EspacoAteABeira = 0.5f;

        public TrechoDePista(Vector3 inicio, Vector3 fim, int faixasNoSentido, int faixasContrarias, float canteiro)
        {
            Inicio = inicio;
            Fim = fim;
            FaixasNoSentido = faixasNoSentido;
            FaixasContrarias = faixasContrarias;
            Canteiro = Math.Max(0f, canteiro);
            Comprimento = Geometria.Distancia2D(inicio, fim);
            Rumo = Geometria.DirecaoNoChao(fim - inicio);
            Direita = Geometria.ADireitaDe(Rumo);
        }

        public Vector3 Inicio { get; }
        public Vector3 Fim { get; }
        public int FaixasNoSentido { get; }
        public int FaixasContrarias { get; }

        /// <summary>Espaço entre as faixas que vão e as que vêm, em metros.</summary>
        public float Canteiro { get; }

        public float Comprimento { get; }
        public Vector3 Rumo { get; }
        public Vector3 Direita { get; }

        public float LarguraDaFaixa { get; private set; } = LarguraPadraoDaFaixa;
        public PropriedadesDoNo NoInicio { get; set; }
        public PropriedadesDoNo NoFim { get; set; }
        public SentidoDaVia Sentido { get; set; }

        public bool MaoDupla => FaixasNoSentido > 0 && FaixasContrarias > 0;

        public Vector3 Meio => (Inicio + Fim) * 0.5f;

        /// <summary>Da linha do meio até a beira direita da pista.</summary>
        public float AteABeiraDireita => MaoDupla
            ? Canteiro / 2f + FaixasNoSentido * LarguraDaFaixa
            : MetadeDaMaoUnica;

        private float AteABeiraEsquerda => MaoDupla
            ? Canteiro / 2f + FaixasContrarias * LarguraDaFaixa
            : MetadeDaMaoUnica;

        /// <summary>Lateral do centro de um carro dessa largura parado junto à beira direita.</summary>
        public float LateralDaBeiraPara(float larguraDoCarro) =>
            AteABeiraDireita - larguraDoCarro / 2f - EspacoAteABeira;

        /// <summary>Metros de lado até parar na beira. Positivo = ainda tem que ir pra direita.</summary>
        public float FaltaAteABeira(Vector3 posicao, float larguraDoCarro) =>
            LateralDaBeiraPara(larguraDoCarro) - Lateral(posicao);

        /// <summary>O quanto a pista montada se afasta da linha do meio, pro lado mais largo.</summary>
        public float AteABeiraMaisLonge => Math.Max(AteABeiraDireita, AteABeiraEsquerda);

        // Em mão única, os nós do jogo ficam no meio do conjunto de faixas.
        private float MetadeDaMaoUnica => (FaixasNoSentido + FaixasContrarias) * LarguraDaFaixa / 2f;

        public TrechoDePista Invertido()
        {
            return new TrechoDePista(Fim, Inicio, FaixasContrarias, FaixasNoSentido, Canteiro);
        }

        /// <summary>Quantos metros o ponto já andou neste trecho.</summary>
        public float Avanco(Vector3 ponto) => Vector3.Dot(Geometria.SemAltura(ponto - Inicio), Rumo);

        public float Lateral(Vector3 ponto) => Vector3.Dot(Geometria.SemAltura(ponto - Inicio), Direita);

        /// <summary>Ponto do trecho a tantos metros do começo e da linha do meio.</summary>
        public Vector3 Ponto(float avanco, float lateral)
        {
            float parte = Comprimento > 0f ? Numeros.Limitar01(avanco / Comprimento) : 0f;
            Vector3 ponto = Inicio + Rumo * avanco + Direita * lateral;
            ponto.Z = Inicio.Z + (Fim.Z - Inicio.Z) * parte;
            return ponto;
        }

        /// <summary>Distância de um ponto até a beira da pista. Zero ou menos = está na pista.</summary>
        public float DistanciaAteAPista(Vector3 ponto)
        {
            float lateral = Lateral(ponto);
            float foraPeloLado = lateral > 0f ? lateral - AteABeiraDireita : -lateral - AteABeiraEsquerda;
            float avanco = Avanco(ponto);
            float foraPelaPonta = Math.Max(-avanco, avanco - Comprimento);
            return Math.Max(foraPeloLado, foraPelaPonta);
        }

        /// <summary>O carro está neste trecho, na mesma altura e mais ou menos alinhado com ele?</summary>
        public bool Contem(Vector3 ponto, Vector3 rumo)
        {
            float avanco = Avanco(ponto);
            if (avanco < -FolgaNasPontas || avanco > Comprimento + FolgaNasPontas)
                return false;

            float lateral = Lateral(ponto);
            return lateral <= AteABeiraDireita + FolgaNoLado
                && lateral >= -(AteABeiraEsquerda + FolgaNoLado)
                && Math.Abs(ponto.Z - Ponto(avanco, 0f).Z) < DiferencaMaximaDeAltura
                && Vector3.Dot(Geometria.DirecaoNoChao(rumo), Rumo) > AlinhamentoMinimo;
        }

        /// <summary>Lateral do meio da faixa do próprio sentido mais perto de onde o carro está.</summary>
        public float CentroDaFaixaMaisPerto(float lateral)
        {
            int faixas = Math.Max(1, FaixasNoSentido);
            float primeira = MaoDupla ? Canteiro / 2f : -faixas * LarguraDaFaixa / 2f;
            int indice = Numeros.Limitar((int)Math.Floor((lateral - primeira) / LarguraDaFaixa), 0, faixas - 1);
            return primeira + (indice + 0.5f) * LarguraDaFaixa;
        }

        /// <summary>
        /// Rua mais estreita que o padrão: encolhe as faixas até a beira medida.
        /// Medida maior que o padrão é ignorada, porque pode incluir calçada.
        /// </summary>
        public void EstreitarAte(float beiraDireitaMedida)
        {
            float faixas = MaoDupla ? FaixasNoSentido : (FaixasNoSentido + FaixasContrarias) / 2f;
            float largura = (beiraDireitaMedida - (MaoDupla ? Canteiro / 2f : 0f)) / faixas;
            if (largura >= LarguraMinimaDaFaixa && largura < LarguraDaFaixa)
                LarguraDaFaixa = largura;
        }

        public override string ToString()
        {
            return Comprimento.ToString("F0") + " m, faixas " + FaixasNoSentido + "/" + FaixasContrarias
                + " de " + LarguraDaFaixa.ToString("F1") + " m, canteiro " + Canteiro.ToString("F1")
                + " m, sentido " + Sentido + ", nó " + (int)NoFim;
        }
    }
}

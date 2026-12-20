using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Os sons do combate. O radar desliza no máximo 3 semitons e os outros bipes
    /// são retos, então aqui o que identifica é o desenho: o do inimigo despenca
    /// uma oitava, o acerto é um estalo bem agudo, a morte são três notas descendo
    /// e a cobertura são duas notas macias subindo.
    /// </summary>
    public static class SonsDoCombate
    {
        public const float DuracaoDoInimigo = 0.09f; // segundos

        private const float NotaDoInimigo = 1800f; // Hz
        private const float NotaDoAcerto = 2600f;
        private const float NotaDaCabeca = 3600f;
        private static readonly float[] NotasDaMorte = { 1047f, 784f, 523f };

        // A troca de parte do corpo: uma nota curta e macia, mais aguda quanto mais alto no corpo.
        private const float NotaDosPes = 400f;
        private const float NotaDaCabecaNaTroca = 1000f;
        private const float DuracaoDaTroca = 0.06f;

        // Cobertura: um intervalo de quinta subindo, que soa como "aqui".
        private const float NotaDaCobertura = 660f;
        private const float SaltoDaCobertura = 1.5f;
        private const float DuracaoDaNotaDaCobertura = 0.07f;
        public const float DuracaoDaCobertura = 2 * DuracaoDaNotaDaCobertura; // segundos, as duas notas

        // Inclinação da mira: uma nota quadrada curta, que não se confunde com a macia da parte do corpo.
        // Cada faixa sobe ou desce um tom inteiro a partir do horizonte.
        private const float NotaDoHorizonte = 700f; // Hz
        private const float SemitonsPorFaixa = 2f;
        private const int FaixaMaisLonge = 9; // 90 graus, olhando reto pra cima ou pra baixo
        public const float DuracaoDaInclinacao = 0.035f; // segundos
        private const float VolumeDaInclinacao = 0.5f; // a nota quadrada soa mais forte que as outras

        private const float DuracaoDoAcerto = 0.03f;
        private const float DuracaoDaCabeca = 0.07f;
        private const float DuracaoDaNotaDaMorte = 0.07f;

        // Quem está longe bipa mais baixo, mas nunca some.
        private const float VolumeMaisLonge = 0.35f;

        /// <param name="lado">-1 = esquerda, 1 = direita.</param>
        /// <param name="atras">Atrás toca uma oitava abaixo.</param>
        /// <param name="proximidade">1 = colado, 0 = no limite do alcance.</param>
        public static void Inimigo(float lado, bool atras, float proximidade, float volume)
        {
            float nota = atras ? NotaDoInimigo / 2f : NotaDoInimigo;
            Tons.Tocar(new Tom
            {
                Frequencia = nota,
                FrequenciaFinal = nota / 2f,
                Duracao = DuracaoDoInimigo,
                Volume = volume * (VolumeMaisLonge + (1f - VolumeMaisLonge) * Numeros.Limitar01(proximidade)),
                Lado = lado,
                Onda = FormaDeOnda.DenteDeSerra,
            });
        }

        /// <param name="lado">-1 = esquerda, 1 = direita.</param>
        /// <param name="atras">Atrás toca uma oitava abaixo, como o do inimigo.</param>
        /// <param name="proximidade">1 = colado, 0 = longe.</param>
        public static void Cobertura(float lado, bool atras, float proximidade, float volume)
        {
            float nota = atras ? NotaDaCobertura / 2f : NotaDaCobertura;
            float forca = volume * (VolumeMaisLonge + (1f - VolumeMaisLonge) * Numeros.Limitar01(proximidade));
            for (int i = 0; i < 2; i++)
            {
                Tons.Tocar(new Tom
                {
                    Frequencia = i == 0 ? nota : nota * SaltoDaCobertura,
                    Duracao = DuracaoDaNotaDaCobertura,
                    Atraso = i * DuracaoDaNotaDaCobertura,
                    Volume = forca,
                    Lado = lado,
                    Onda = FormaDeOnda.Triangulo,
                });
            }
        }

        /// <param name="altura">0 = pés, 1 = cabeça.</param>
        public static void ParteDoCorpo(float altura, float volume)
        {
            float nota = NotaDosPes + (NotaDaCabecaNaTroca - NotaDosPes) * Numeros.Limitar01(altura);
            Tons.Tocar(new Tom
            {
                Frequencia = nota,
                Duracao = DuracaoDaTroca,
                Volume = volume,
                Onda = FormaDeOnda.Triangulo,
            });
        }

        /// <param name="faixa">0 = horizonte, positivo pra cima, negativo pra baixo.</param>
        public static void Inclinacao(int faixa, float volume)
        {
            int limitada = Numeros.Limitar(faixa, -FaixaMaisLonge, FaixaMaisLonge);
            Tons.Tocar(new Tom
            {
                Frequencia = NotaDoHorizonte * (float)Math.Pow(2.0, limitada * SemitonsPorFaixa / 12.0),
                Duracao = DuracaoDaInclinacao,
                Volume = volume * VolumeDaInclinacao,
                Onda = FormaDeOnda.Quadrada,
            });
        }

        public static void Acerto(float volume) => Nota(NotaDoAcerto, DuracaoDoAcerto, 0f, volume);

        public static void TiroNaCabeca(float volume)
        {
            Nota(NotaDoAcerto, DuracaoDoAcerto, 0f, volume);
            Nota(NotaDaCabeca, DuracaoDaCabeca, DuracaoDoAcerto, volume);
        }

        public static void Morte(float volume) => Morte(volume, 0f);

        /// <summary>A cabeça e depois a morte, nunca uma por cima da outra.</summary>
        public static void MorteComTiroNaCabeca(float volume)
        {
            TiroNaCabeca(volume);
            Morte(volume, DuracaoDoAcerto + DuracaoDaCabeca);
        }

        private static void Morte(float volume, float atraso)
        {
            for (int i = 0; i < NotasDaMorte.Length; i++)
                Nota(NotasDaMorte[i], DuracaoDaNotaDaMorte, atraso + i * DuracaoDaNotaDaMorte, volume);
        }

        private static void Nota(float frequencia, float duracao, float atraso, float volume)
        {
            Tons.Tocar(new Tom
            {
                Frequencia = frequencia,
                Duracao = duracao,
                Atraso = atraso,
                Volume = volume,
                Onda = FormaDeOnda.Seno,
            });
        }
    }
}

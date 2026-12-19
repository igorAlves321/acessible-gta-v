namespace GtaAcessivel
{
    /// <summary>
    /// Os sons do combate. O radar desliza no máximo 3 semitons e os outros bipes
    /// são retos, então aqui o que identifica é o desenho: o do inimigo despenca
    /// uma oitava, o acerto é um estalo bem agudo e a morte são três notas descendo.
    /// </summary>
    public static class SonsDoCombate
    {
        public const float DuracaoDoInimigo = 0.09f; // segundos

        private const float NotaDoInimigo = 1800f; // Hz
        private const float NotaDoAcerto = 2600f;
        private const float NotaDaCabeca = 3600f;
        private static readonly float[] NotasDaMorte = { 1047f, 784f, 523f };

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

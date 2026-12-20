namespace GtaAcessivel
{
    /// <summary>
    /// O bipe que guia até o alvo debaixo d'água. O lado do fone é o lado do alvo;
    /// a nota sobe se ele está acima e desce se está abaixo; atrás, a nota é mais
    /// grave; e o ritmo acelera quanto mais perto.
    /// </summary>
    internal static class BipeNaAgua
    {
        private const float NotaAFrente = 523f;
        private const float NotaAtras = 392f;

        /// <summary>Quanto a nota desliza quando o alvo está acima ou abaixo: uma quinta.</summary>
        private const float DeslizeDeAltura = 1.5f;

        /// <summary>Menos que isso de altura conta como no mesmo nível.</summary>
        public const float DesnivelQueImportaM = 2f;

        private const float Duracao = 0.09f; // segundos
        private const float Volume = 0.25f;

        private const int IntervaloMinimoMs = 250;
        private const int IntervaloMaximoMs = 1500;
        private const float MsPorMetro = 15f;

        public static int IntervaloMs(float distancia) =>
            (int)Numeros.Limitar(distancia * MsPorMetro, IntervaloMinimoMs, IntervaloMaximoMs);

        /// <param name="lado">-1 esquerda, 1 direita.</param>
        /// <param name="desnivel">Metros do alvo acima (positivo) ou abaixo (negativo).</param>
        public static void Tocar(float lado, bool atras, float desnivel)
        {
            float nota = atras ? NotaAtras : NotaAFrente;
            float final = nota;
            if (desnivel >= DesnivelQueImportaM)
                final = nota * DeslizeDeAltura;
            else if (desnivel <= -DesnivelQueImportaM)
                final = nota / DeslizeDeAltura;

            Tons.Tocar(new Tom
            {
                Frequencia = nota,
                FrequenciaFinal = final,
                Duracao = Duracao,
                Volume = Volume,
                Lado = lado,
                Onda = FormaDeOnda.Seno,
            });
        }
    }
}

namespace GtaAcessivel
{
    /// <summary>
    /// O bipe de quem te vê: uma nota que desce, do lado da pessoa. Achar o jogador
    /// toca duas, mais agudas, pra não confundir com o "te vê".
    /// </summary>
    internal static class TonsDaFurtividade
    {
        private const float NotaDeQuemVe = 660f;
        private const float NotaFinalDeQuemVe = 495f;
        private const float NotaDeQuemAchou = 990f;
        private const float NotaFinalDeQuemAchou = 740f;
        private const float Duracao = 0.12f; // segundos
        private const float AtrasoDoSegundo = 0.16f;
        private const float Volume = 0.3f;

        public static void Tocar(bool achou, float lado)
        {
            float nota = achou ? NotaDeQuemAchou : NotaDeQuemVe;
            float final = achou ? NotaFinalDeQuemAchou : NotaFinalDeQuemVe;
            Tons.Tocar(Bipe(nota, final, lado, 0f));
            if (achou)
                Tons.Tocar(Bipe(nota, final, lado, AtrasoDoSegundo));
        }

        private static Tom Bipe(float nota, float final, float lado, float atraso) => new Tom
        {
            Frequencia = nota,
            FrequenciaFinal = final,
            Duracao = Duracao,
            Volume = Volume,
            Lado = lado,
            Atraso = atraso,
            Onda = FormaDeOnda.Triangulo,
        };
    }
}

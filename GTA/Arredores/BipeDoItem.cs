namespace GtaAcessivel
{
    /// <summary>
    /// O som do item no chão: um "bip" curto e cheio, imitando o do City, gerado aqui. Não
    /// parece o sininho do objetivo, pra ninguém ir atrás da coisa errada.
    /// </summary>
    internal static class BipeDoItem
    {
        private const float DuracaoS = 0.087f;

        /// <summary>Bem maior que a duração: o bipe soa por igual e acaba de uma vez.</summary>
        private const float SemSumirS = 1f;

        /// <summary>Atrás soa mais grave e sem brilho, porque o lado do fone não diz frente ou trás.</summary>
        private const float NotaAtras = 0.75f;

        private static readonly ParcialDoSino[] Bipe =
        {
            new ParcialDoSino(786f, 0.75f, SemSumirS),
            new ParcialDoSino(3138f, 0.17f, SemSumirS),
            new ParcialDoSino(7058f, 0.07f, SemSumirS),
        };

        private static readonly ParcialDoSino[] BipeAbafado =
        {
            new ParcialDoSino(786f, 0.75f, SemSumirS),
        };

        /// <param name="direita">-1 esquerda, 1 direita.</param>
        public static void Tocar(bool atras, float direita, float volume) => Tons.Tocar(new TomDeSino
        {
            Parciais = atras ? BipeAbafado : Bipe,
            Duracao = DuracaoS,
            Nota = atras ? NotaAtras : 1f,
            Volume = Numeros.Limitar01(volume),
            Lado = direita,
        });
    }
}

using System;

namespace GtaAcessivel
{
    /// <summary>Contas pequenas que vários recursos usam.</summary>
    public static class Numeros
    {
        public static float Limitar(float valor, float min, float max)
        {
            return valor < min ? min : (valor > max ? max : valor);
        }

        public static int Limitar(int valor, int min, int max)
        {
            return valor < min ? min : (valor > max ? max : valor);
        }

        public static float Limitar01(float valor) => Limitar(valor, 0f, 1f);

        /// <summary>Parte de um total em porcentagem ("85%"). Um resto pequeno dá 1%, nunca 0%.</summary>
        public static string Porcentagem(float parte, float total)
        {
            return total <= 0f ? Texto.De("desconhecido") : (int)Math.Ceiling(Limitar01(parte / total) * 100f) + "%";
        }

        /// <summary>Anda numa lista que dá a volta: depois do último vem o primeiro, e vice-versa.</summary>
        /// <returns>O índice de antes, sem mexer, se a lista está vazia.</returns>
        public static int AndarEmCirculo(int indice, int passo, int total)
        {
            if (total <= 0)
                return indice;

            return ((indice + passo) % total + total) % total;
        }
    }
}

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
        /// <param name="total">Pelo menos 1: numa lista vazia não há pra onde andar, e isso é erro de quem chama.</param>
        public static int AndarEmCirculo(int indice, int passo, int total)
        {
            if (total <= 0)
                throw new ArgumentOutOfRangeException(nameof(total), total, "Lista vazia: não dá pra andar em círculo.");

            return ((indice + passo) % total + total) % total;
        }
    }
}

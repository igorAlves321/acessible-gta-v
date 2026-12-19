using System;
using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Todo texto do mod que vai ser falado passa por aqui, pra sair no idioma
    /// escolhido. Chame na hora de falar: um texto guardado num campo estático
    /// ficaria preso no idioma de antes.
    /// </summary>
    public static class Texto
    {
        // Uma tradução com a lacuna errada falha igual a cada fala: avisa uma vez só.
        private static readonly HashSet<string> ComErro = new HashSet<string>();

        /// <summary>Um texto fixo: Texto.De("Celular guardado").</summary>
        public static string De(string texto) => Idioma.Traduzir(texto);

        /// <summary>Um texto com lacunas: Texto.De("Em chamada com {0}", nome).</summary>
        public static string De(string modelo, params object[] partes)
        {
            string traduzido = Idioma.Traduzir(modelo);
            try
            {
                return string.Format(Idioma.Cultura, traduzido, partes);
            }
            catch (FormatException ex)
            {
                if (ComErro.Add(traduzido))
                    Log.Erro("Idioma: tradução com lacuna errada: " + traduzido, ex);

                return string.Format(Idioma.Cultura, modelo, partes);
            }
        }
    }
}

using System;

namespace GtaAcessivel
{
    /// <summary>Distâncias em palavras, iguais em todos os recursos.</summary>
    public static class TextoDeDistancia
    {
        /// <summary>"menos de 1 metro", "1 metro", "12 metros".</summary>
        public static string Metros(float metros)
        {
            int inteiro = (int)Math.Round(metros);
            if (inteiro < 1)
                return "menos de 1 metro";
            return inteiro == 1 ? "1 metro" : inteiro + " metros";
        }

        /// <summary>Em metros até 1 km; daí em diante, em quilômetros ("2,4 quilômetros").</summary>
        public static string MetrosOuQuilometros(float metros)
        {
            if (metros < 1000f)
                return Metros(metros);

            string km = (metros / 1000f).ToString("0.#", Idioma.PtBr);
            return km + (km == "1" ? " quilômetro" : " quilômetros");
        }
    }
}

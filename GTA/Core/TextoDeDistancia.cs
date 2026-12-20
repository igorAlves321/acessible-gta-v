using System;

namespace GtaAcessivel
{
    /// <summary>Distâncias em palavras, iguais em todos os recursos.</summary>
    public static class TextoDeDistancia
    {
        // Aviso de algo que vem pela frente: perto, de 10 em 10 metros; a partir
        // de 100, de 50 em 50. Lá longe a dezena muda a cada segundo, só alonga
        // a fala e não muda o que o jogador faz.
        private const float PassoCurtoDoAvisoM = 10f;
        private const float PassoLongoDoAvisoM = 50f;
        private const float InicioDoPassoLongoM = 100f;

        /// <summary>"menos de 1 metro", "1 metro", "12 metros".</summary>
        public static string Metros(float metros)
        {
            int inteiro = (int)Math.Round(metros);
            if (inteiro < 1)
                return Texto.De("menos de 1 metro");
            return inteiro == 1 ? Texto.De("1 metro") : Texto.De("{0} metros", inteiro);
        }

        /// <summary>De 10 em 10 metros, pra aviso com o carro andando ("60 metros"). Nunca menos de 10.</summary>
        public static string MetrosRedondos(float metros)
        {
            return Texto.De("{0} metros", Math.Max(10, (int)Math.Round(metros / 10f) * 10));
        }

        /// <summary>
        /// O número redondo de metros pra um aviso que vem antes de chegar (120,
        /// 250): de 10 em 10 abaixo de 100 metros, de 50 em 50 daí pra cima. Nunca
        /// menos que um passo. Só o número, pra frase que já diz "metros".
        /// </summary>
        public static int MetrosParaAviso(float metros)
        {
            float passo = metros < InicioDoPassoLongoM ? PassoCurtoDoAvisoM : PassoLongoDoAvisoM;
            double redondo = Math.Round(metros / passo, MidpointRounding.AwayFromZero) * passo;
            return (int)Math.Max(passo, redondo);
        }

        /// <summary>Em metros até 1 km; daí em diante, em quilômetros ("2,4 quilômetros").</summary>
        public static string MetrosOuQuilometros(float metros)
        {
            if (metros < 1000f)
                return Metros(metros);

            string km = (metros / 1000f).ToString("0.#", Idioma.Cultura);
            return km == "1" ? Texto.De("1 quilômetro") : Texto.De("{0} quilômetros", km);
        }
    }
}

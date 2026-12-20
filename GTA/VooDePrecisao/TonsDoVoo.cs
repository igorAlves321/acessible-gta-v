using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Os dois bipes do voo de precisão. Não toca nada: só monta o Tom.
    ///
    /// - Altura: um seno que sobe com a altura do chão. A escala é de dobras
    ///   ("10 metros a mais" perto do chão muda tanto quanto "100 a mais" lá em
    ///   cima), porque é perto do chão que a diferença de poucos metros importa.
    ///   Fica mais rápido quanto mais baixo.
    /// - Alvo: um triângulo do lado do alvo, logo depois. A nota desliza pra cima
    ///   se o alvo está mais alto e pra baixo se está mais baixo; atrás, é mais
    ///   grave, como o bipe do alvo. Bem em cima do alvo vira um seno agudo.
    /// </summary>
    internal static class TonsDoVoo
    {
        // Altura: 180 Hz no chão, cada dobra de (altura + 10 m) sobe 0,6 oitava.
        private const float NotaNoChao = 180f;
        private const float MetrosDaPrimeiraDobra = 10f;
        private const float OitavasPorDobra = 0.6f;
        private const float NotaMaximaDaAltura = 1500f;
        private const float DuracaoDaAltura = 0.05f; // segundos

        // Ritmo pela altura.
        private const float BaixoDemais = 10f;
        private const float Baixo = 50f;
        private const int RitmoBemBaixoMs = 250;
        private const int RitmoBaixoMs = 500;
        private const int RitmoAltoMs = 900;

        // Alvo.
        private const float NotaDoAlvo = 520f;
        private const float NotaEmCimaDoAlvo = 1040f;
        private const float GraveAtras = 0.75f;
        private const float DeslizeMaximo = 2f;  // uma oitava pra cima ou pra baixo
        private const float DuracaoDoAlvo = 0.07f;
        private const float AtrasoDoAlvo = 0.09f;

        /// <summary>De quanto em quanto tempo os bipes tocam a esta altura.</summary>
        public static int RitmoMs(float metros)
        {
            if (metros < BaixoDemais)
                return RitmoBemBaixoMs;
            return metros < Baixo ? RitmoBaixoMs : RitmoAltoMs;
        }

        public static float NotaDaAltura(float metros)
        {
            double dobras = Math.Log(1.0 + Math.Max(0f, metros) / MetrosDaPrimeiraDobra, 2.0);
            double nota = NotaNoChao * Math.Pow(2.0, dobras * OitavasPorDobra);
            return (float)Math.Min(nota, NotaMaximaDaAltura);
        }

        public static Tom DaAltura(float metros, float volume) => new Tom
        {
            Frequencia = NotaDaAltura(metros),
            Duracao = DuracaoDaAltura,
            Volume = volume,
            Onda = FormaDeOnda.Seno,
        };

        /// <param name="frente">De -1 a 1, como em Geometria.LadoDoAlvo.</param>
        /// <param name="direita">De -1 a 1.</param>
        /// <param name="subida">Seno do ângulo até o alvo: 1 bem acima, -1 bem abaixo.</param>
        /// <param name="emCima">Já está sobre o alvo: o lado não importa mais.</param>
        public static Tom DoAlvo(float frente, float direita, float subida, bool emCima, float volume)
        {
            if (emCima)
            {
                return new Tom
                {
                    Frequencia = NotaEmCimaDoAlvo,
                    Duracao = DuracaoDoAlvo,
                    Volume = volume,
                    Atraso = AtrasoDoAlvo,
                    Onda = FormaDeOnda.Seno,
                };
            }

            float nota = frente < 0f ? NotaDoAlvo * GraveAtras : NotaDoAlvo;
            float deslize = (float)Math.Pow(DeslizeMaximo, Numeros.Limitar(subida, -1f, 1f));
            return new Tom
            {
                Frequencia = nota,
                FrequenciaFinal = nota * deslize,
                Duracao = DuracaoDoAlvo,
                Volume = volume,
                Lado = direita,
                Atraso = AtrasoDoAlvo,
                Onda = FormaDeOnda.Triangulo,
            };
        }

        /// <summary>Quanto dura o par de bipes, em ms, pra os outros bipes do mod esperarem.</summary>
        public static int DuracaoDoParMs => (int)((AtrasoDoAlvo + DuracaoDoAlvo) * 1000f);
    }
}

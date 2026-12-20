using System;

namespace GtaAcessivel
{
    /// <summary>
    /// O bipe do guia de manobra, pra corrigir sem esperar a fala:
    /// - sai do lado em que o alvo está, mais forte quanto mais longe pro lado;
    /// - agudo com o alvo à frente, grave com ele atrás;
    /// - mais rápido quanto mais perto;
    /// - centrado, ganha uma segunda nota mais alta logo depois;
    /// - com um veículo alvo andando, a nota sobe se você precisa acelerar pra
    ///   acompanhar ele e desce se precisa frear;
    /// - no ponto, um acorde calmo de vez em quando, pra saber que é só parar.
    ///
    /// Onda triangular, diferente do bipe do alvo (seno), pra não confundir os dois.
    /// </summary>
    public sealed class TonsDaManobra
    {
        private const float NotaAFrenteHz = 620f;
        private const float NotaAtrasHz = 310f;
        private const float QuintaAcima = 1.5f;
        private const float DuracaoS = 0.05f;
        private const float AtrasoDaSegundaNotaS = 0.07f;
        private const float Volume = 0.3f;

        // Nota que desliza precisa durar mais pra ser ouvida subindo ou descendo.
        private const float DuracaoDeslizandoS = 0.1f;
        private const float DeslizeDeVelocidade = 1.25f;

        // Lado do fone no máximo a partir desses metros de lado.
        private const float LadoCheioM = 3f;

        // Do mais perto ao mais longe: o intervalo entre bipes cresce com a distância.
        private const int IntervaloMinimoMs = 90;
        private const int IntervaloMaximoMs = 900;
        private const float MsPorMetro = 30f;

        private const int IntervaloNoPontoMs = 1400;

        private int _proximoEm;

        /// <summary>O próximo bipe sai logo, sem esperar o intervalo de antes.</summary>
        public void Reiniciar() => _proximoEm = 0;

        public void Tocar(MedidaDaManobra medida, int agora)
        {
            if (agora < _proximoEm)
                return;

            if (medida.Chegou)
            {
                TocarNoPonto();
                _proximoEm = agora + IntervaloNoPontoMs;
                return;
            }

            float nota = medida.Frente >= 0f ? NotaAFrenteHz : NotaAtrasHz;
            float lado = Numeros.Limitar(medida.Lado / LadoCheioM, -1f, 1f);
            Tons.Tocar(new Tom
            {
                Frequencia = nota, FrequenciaFinal = nota * Deslize(medida), Duracao = Deslizando(medida) ? DuracaoDeslizandoS : DuracaoS,
                Volume = Volume, Lado = lado, Onda = FormaDeOnda.Triangulo,
            });

            if (Math.Abs(medida.Lado) < FalaDaManobra.CentradoM)
                Tons.Tocar(new Tom
                {
                    Frequencia = nota * QuintaAcima, Duracao = DuracaoS, Volume = Volume,
                    Lado = lado, Atraso = AtrasoDaSegundaNotaS, Onda = FormaDeOnda.Triangulo,
                });

            int intervalo = (int)(IntervaloMinimoMs + medida.Distancia * MsPorMetro);
            _proximoEm = agora + Numeros.Limitar(intervalo, IntervaloMinimoMs, IntervaloMaximoMs);
        }

        private static bool Deslizando(MedidaDaManobra medida) =>
            medida.AlvoAndando && Math.Abs(medida.VelocidadeRelativa) >= FalaDaManobra.MesmaVelocidadeMs;

        /// <summary>Mais lento que o alvo: sobe (acelere). Mais rápido: desce (freie).</summary>
        private static float Deslize(MedidaDaManobra medida)
        {
            if (!Deslizando(medida))
                return 1f;
            return medida.VelocidadeRelativa < 0f ? DeslizeDeVelocidade : 1f / DeslizeDeVelocidade;
        }

        private static void TocarNoPonto()
        {
            // As duas notas juntas: um acorde, que nenhum bipe de distância faz.
            Tons.Tocar(new Tom { Frequencia = NotaAFrenteHz, Duracao = DuracaoS * 3f, Volume = Volume, Onda = FormaDeOnda.Triangulo });
            Tons.Tocar(new Tom { Frequencia = NotaAFrenteHz * QuintaAcima, Duracao = DuracaoS * 3f, Volume = Volume, Onda = FormaDeOnda.Triangulo });
        }
    }
}

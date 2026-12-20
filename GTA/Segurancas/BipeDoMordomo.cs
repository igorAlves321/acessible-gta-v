using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Um bipe que sai do lado em que o mordomo está, pra achar ele pelo ouvido.
    /// Mais rápido quanto mais perto, e mais grave quando ele está atrás. A nota
    /// sobe dentro do bipe, pra não confundir com o radar nem com o bipe do alvo.
    /// </summary>
    internal sealed class BipeDoMordomo
    {
        private const float NotaInicial = 620f; // Hz
        private const float NotaFinal = 930f;
        private const float GraveAtras = 0.75f;
        private const float Duracao = 0.07f; // segundos
        private const float Volume = 0.25f;

        // Ritmo: a 5 metros ou menos bipa a cada 250 ms; a 150 metros ou mais, a cada 1,5 s.
        private const float DistanciaPerto = 5f;
        private const float DistanciaLonge = 150f;
        private const int RitmoPertoMs = 250;
        private const int RitmoLongeMs = 1500;

        private int _proximo;

        /// <summary>Quanto tempo o bipe ocupa, pra os outros bipes esperarem.</summary>
        public static int DuracaoMs => (int)(Duracao * 1000f);

        /// <summary>Toca se já está na hora. True se tocou.</summary>
        public bool Tocar(Entity eu, Vector3 mordomo, int agora)
        {
            if (agora < _proximo)
                return false;

            float distancia = Geometria.Distancia2D(eu.Position, mordomo);
            _proximo = agora + Ritmo(distancia);

            Geometria.LadoDoAlvo(eu, mordomo, out float frente, out float direita);
            float grave = frente < 0f ? GraveAtras : 1f;
            Tons.Tocar(new Tom
            {
                Frequencia = NotaInicial * grave,
                FrequenciaFinal = NotaFinal * grave,
                Duracao = Duracao,
                Volume = Volume,
                Lado = direita,
                Onda = FormaDeOnda.Triangulo,
            });
            return true;
        }

        /// <summary>Volta a bipar na hora, na próxima chamada.</summary>
        public void Reiniciar() => _proximo = 0;

        private static int Ritmo(float distancia)
        {
            float fator = Numeros.Limitar01((distancia - DistanciaPerto) / (DistanciaLonge - DistanciaPerto));
            return RitmoPertoMs + (int)Math.Round((RitmoLongeMs - RitmoPertoMs) * fator);
        }
    }
}

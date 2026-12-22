using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O som do alvo marcado, pessoa ou lugar, igual ao rastreio do City:
    /// - um sininho, do lado do fone em que o alvo está;
    /// - mais rápido quanto mais perto, como um detector de metais;
    /// - mais agudo com o alvo acima de você, mais grave com ele abaixo;
    /// - abafado com o alvo atrás, porque o lado do fone não diz frente ou trás.
    /// Os sons são gerados aqui, imitando os do City, sem arquivo de áudio.
    /// </summary>
    internal static class BipeDoAlvo
    {
        private const float IntervaloLongeMs = 1027f;
        private const float IntervaloPertoMs = 180f;
        private const float DistanciaLongeM = 60f;
        private const float DistanciaPertoM = 3f;

        /// <summary>Menos que isso de altura conta como no mesmo nível.</summary>
        private const float DesnivelQueImportaM = 2f;
        private const float NotaAcima = 1.18f;
        private const float NotaAbaixo = 0.84f;

        private const float Volume = 0.7f;
        private const float DuracaoS = 0.4f;

        /// <summary>O brilho dá o "tim", e as duas notas graves são o que fica soando.</summary>
        private static readonly ParcialDoSino[] Sininho =
        {
            new ParcialDoSino(14470f, 0.6f, 0.036f),
            new ParcialDoSino(11200f, 0.36f, 0.055f),
            new ParcialDoSino(9522f, 0.07f, 0.037f),
            new ParcialDoSino(3740f, 0.09f, 0.047f),
            new ParcialDoSino(4055f, 0.05f, 0.079f),
            new ParcialDoSino(1410f, 0.045f, 0.237f),
            new ParcialDoSino(680f, 0.05f, 0.225f),
        };

        /// <summary>Sem o brilho, e com as graves mais fortes pra não sumir no som do jogo.</summary>
        private static readonly ParcialDoSino[] SininhoAbafado =
        {
            new ParcialDoSino(1410f, 0.14f, 0.12f),
            new ParcialDoSino(680f, 0.2f, 0.15f),
        };

        private static readonly ParcialDoSino[] Chegada =
        {
            new ParcialDoSino(1964f, 0.24f, 0.03f),
            new ParcialDoSino(3143f, 0.2f, 0.03f),
            new ParcialDoSino(3203f, 0.17f, 0.03f),
            new ParcialDoSino(575f, 0.13f, 0.036f),
        };

        // Três toques, cada um mais fraco, como um eco.
        private static readonly float[] ForcaDosToquesDaChegada = { 1f, 0.55f, 0.15f };
        private const float EntreToquesDaChegadaS = 0.125f;
        private const float DuracaoDaChegadaS = 0.12f;

        public static int IntervaloMs(float distancia)
        {
            float fracao = Numeros.Limitar01((distancia - DistanciaPertoM) / (DistanciaLongeM - DistanciaPertoM));
            return (int)(IntervaloPertoMs + fracao * (IntervaloLongeMs - IntervaloPertoMs));
        }

        /// <summary>Distância contando a altura, menos quando o destino veio sem ela (Z = 0), como o waypoint longe.</summary>
        public static float Distancia(Vector3 de, Vector3 alvo) =>
            SemAltura(alvo) ? Geometria.Distancia2D(de, alvo) : de.DistanceTo(alvo);

        /// <param name="direita">-1 esquerda, 1 direita.</param>
        public static void Tocar(Vector3 de, Vector3 alvo, bool atras, float direita) => Tons.Tocar(new TomDeSino
        {
            Parciais = atras ? SininhoAbafado : Sininho,
            Duracao = DuracaoS,
            Nota = SemAltura(alvo) ? 1f : NotaPelaAltura(alvo.Z - de.Z),
            Volume = Volume,
            Lado = direita,
        });

        public static void TocarChegada()
        {
            for (int i = 0; i < ForcaDosToquesDaChegada.Length; i++)
                Tons.Tocar(new TomDeSino
                {
                    Parciais = Chegada,
                    Duracao = DuracaoDaChegadaS,
                    Nota = 1f,
                    Volume = Volume * ForcaDosToquesDaChegada[i],
                    Atraso = i * EntreToquesDaChegadaS,
                });
        }

        private static float NotaPelaAltura(float desnivel)
        {
            if (desnivel >= DesnivelQueImportaM)
                return NotaAcima;
            return desnivel <= -DesnivelQueImportaM ? NotaAbaixo : 1f;
        }

        private static bool SemAltura(Vector3 alvo) => alvo.Z == 0f;
    }
}

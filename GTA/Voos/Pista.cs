using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Uma pista de pouso, com sentido: o avião decola e pousa do início pro fim.</summary>
    internal sealed class Pista
    {
        public Pista(string nome, Vector3 inicio, Vector3 fim)
        {
            Nome = nome;
            Inicio = inicio;
            Fim = fim;
        }

        /// <summary>Em português. Use NomeFalado pra falar.</summary>
        public string Nome { get; }

        public string NomeFalado => Texto.De(Nome);

        public Vector3 Inicio { get; }

        public Vector3 Fim { get; }

        public Vector3 Meio => (Inicio + Fim) * 0.5f;

        /// <summary>Direção no chão, do início pro fim.</summary>
        public Vector3 Rumo => Geometria.DirecaoNoChao(Fim - Inicio);

        /// <summary>Heading do GTA de quem anda do início pro fim.</summary>
        public float Heading => Geometria.HeadingDe(Fim - Inicio);

        public float Comprimento => Geometria.Distancia2D(Inicio, Fim);

        /// <summary>Ponto da linha do meio da pista, a tantos metros do início, na altura do início.</summary>
        public Vector3 Ponto(float metrosDoInicio) => Inicio + Rumo * metrosDoInicio;

        public Pista Invertida() => new Pista(Nome, Fim, Inicio);

        /// <summary>O sentido que começa na ponta mais perto de quem chega: ele pousa sem dar a volta.</summary>
        public Pista NoSentidoDe(Vector3 vindoDe)
        {
            return Geometria.Distancia2D(vindoDe, Inicio) <= Geometria.Distancia2D(vindoDe, Fim) ? this : Invertida();
        }

        /// <summary>Distância até o meio da pista, no chão.</summary>
        public float DistanciaAte(Vector3 ponto) => Geometria.Distancia2D(ponto, Meio);
    }
}

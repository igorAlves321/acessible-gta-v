using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quem não sai do lugar, mesmo com a roda girando: encostado numa
    /// parede o carro treme, e a velocidade sozinha engana.
    /// </summary>
    internal sealed class DetectorDeEmpacado
    {
        private readonly int _limiteMs;
        private readonly float _raio;
        private Vector3 _lugar;
        private int _desde;

        /// <param name="limiteMs">Quanto tempo no mesmo lugar conta como empacado.</param>
        /// <param name="raio">Até quantos metros ainda é o mesmo lugar.</param>
        public DetectorDeEmpacado(int limiteMs, float raio)
        {
            _limiteMs = limiteMs;
            _raio = raio;
        }

        public void Reiniciar(Vector3 aqui, int agora)
        {
            _lugar = aqui;
            _desde = agora;
        }

        /// <summary>True quando o limite passou. Nesse caso, começa a contar de novo.</summary>
        public bool Empacou(Vector3 aqui, int agora)
        {
            if (Geometria.Distancia2D(aqui, _lugar) <= _raio && agora - _desde < _limiteMs)
                return false;

            bool empacou = Geometria.Distancia2D(aqui, _lugar) <= _raio;
            Reiniciar(aqui, agora);
            return empacou;
        }
    }
}

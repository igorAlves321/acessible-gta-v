using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Conta quantas vezes a tarefa foi refeita sem sair do lugar. Se saiu, a conta recomeça.</summary>
    internal sealed class Tentativas
    {
        private const float DistanciaQueContaComoAvanco = 10f;

        private readonly int _maximo;
        private Vector3 _ultimoLugar;
        private int _feitas;

        public Tentativas(int maximo)
        {
            _maximo = maximo;
        }

        /// <summary>Está tentando de novo no mesmo lugar.</summary>
        public bool Repetindo => _feitas > 0;

        public void Reiniciar(Vector3 aqui)
        {
            _ultimoLugar = aqui;
            _feitas = 0;
        }

        /// <summary>Anota mais uma tentativa. False se já gastou todas neste lugar.</summary>
        public bool PodeTentar(Vector3 aqui)
        {
            if (Geometria.Distancia2D(aqui, _ultimoLugar) > DistanciaQueContaComoAvanco)
            {
                Reiniciar(aqui);
                return true;
            }

            _feitas++;
            return _feitas <= _maximo;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Lembra os marcadores do mapa já falados, pra quem fica rodando perto de um
    /// lugar não ouvir o nome dele de novo. O lugar volta a valer depois que o
    /// jogador se afasta bem.
    /// </summary>
    internal sealed class LugaresAvisados
    {
        private readonly float _distanciaParaEsquecer;
        private readonly Dictionary<int, Vector3> _avisados = new Dictionary<int, Vector3>();

        /// <param name="distanciaParaEsquecer">Em metros. Maior que o raio do aviso, senão quem está no limite ouviria de novo.</param>
        public LugaresAvisados(float distanciaParaEsquecer)
        {
            _distanciaParaEsquecer = distanciaParaEsquecer;
        }

        public bool JaAvisou(int marcador) => _avisados.ContainsKey(marcador);

        public void Marcar(int marcador, Vector3 ponto) => _avisados[marcador] = ponto;

        public void EsquecerLonge(Vector3 jogador)
        {
            List<int> longe = _avisados
                .Where(par => Geometria.Distancia2D(par.Value, jogador) > _distanciaParaEsquecer)
                .Select(par => par.Key)
                .ToList();

            foreach (int marcador in longe)
                _avisados.Remove(marcador);
        }
    }
}

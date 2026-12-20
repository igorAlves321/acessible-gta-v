using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Segunda etapa da cobertura: de cada lugar candidato, três raios vão em
    /// direção ao inimigo, um no meio e um de cada lado do corpo. O lugar só
    /// vale se os três batem logo ali: poste, hidrante e ponta de muro estreita
    /// deixam um lado de fora e não contam.
    ///
    /// Uso: Lancar(), depois Terminou() a cada frame até dar true, e TentarAchar().
    /// </summary>
    internal sealed class ConfirmacaoDeCobertura
    {
        public const int MaximoDeLugares = 3;
        private const int RaiosPorLugar = 3;

        // O peito de quem está agachado: atrás de uma mureta, é o que precisa ficar escondido.
        private const float AlturaDoPeitoAgachado = 0.9f; // metros acima dos pés

        /// <summary>Meia largura do corpo com folga: obstáculo mais estreito que o dobro disso deixa o ombro de fora.</summary>
        private const float MeiaLargura = 0.35f; // metros

        /// <summary>A proteção tem que estar a um passo do lugar; mais longe, ela não esconde quem está ali.</summary>
        private const float ParedeAte = 1.5f; // metros

        private const float RaioDoRaio = 0.1f;
        private const int EsperaMaximaMs = 700;

        private readonly GrupoDeSondas _raios = new GrupoDeSondas(MaximoDeLugares * RaiosPorLugar, EsperaMaximaMs);
        private readonly List<Vector3> _lugares = new List<Vector3>();
        private float _alturaDosPes;

        public bool Ativa => _raios.Ativo;

        /// <param name="lugares">Do mais perto pro mais longe; só os primeiros MaximoDeLugares são conferidos.</param>
        /// <param name="agora">Relogio.Agora.</param>
        public void Lancar(IList<Vector3> lugares, Vector3 inimigo, float alturaDosPes, Ped jogador, int agora)
        {
            _lugares.Clear();
            _alturaDosPes = alturaDosPes;
            _raios.Comecar(agora);

            for (int i = 0; i < lugares.Count && i < MaximoDeLugares; i++)
            {
                Vector3 lugar = lugares[i];
                _lugares.Add(lugar);

                Vector3 rumo = Geometria.DirecaoNoChao(inimigo - lugar);
                Vector3 lado = Geometria.ADireitaDe(rumo) * MeiaLargura;
                var peito = new Vector3(lugar.X, lugar.Y, alturaDosPes + AlturaDoPeitoAgachado);

                LancarRaio(i, 0, peito, rumo, jogador);
                LancarRaio(i, 1, peito - lado, rumo, jogador);
                LancarRaio(i, 2, peito + lado, rumo, jogador);
            }
        }

        private void LancarRaio(int lugar, int raio, Vector3 origem, Vector3 rumo, Ped jogador)
        {
            _raios.Sondas[lugar * RaiosPorLugar + raio]
                .Lancar(origem, rumo, ParedeAte, RaioDoRaio, BuscaDeCobertura.Camadas, jogador);
        }

        public bool Terminou(int agora) => _raios.Terminou(agora);

        /// <summary>O primeiro lugar (o mais perto) em que os três raios bateram. False se nenhum esconde.</summary>
        public bool TentarAchar(out Vector3 lugar)
        {
            for (int i = 0; i < _lugares.Count; i++)
            {
                if (Esconde(i))
                {
                    lugar = _lugares[i];
                    return true;
                }
            }

            lugar = Vector3.Zero;
            return false;
        }

        private bool Esconde(int lugar)
        {
            for (int raio = 0; raio < RaiosPorLugar; raio++)
            {
                if (!_raios.Bateu(lugar * RaiosPorLugar + raio, _alturaDosPes))
                    return false;
            }

            return true;
        }
    }
}

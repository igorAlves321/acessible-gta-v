using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Marcou um lugar no mapa, o bipe já guia até ele, sem escolher mais nada. Em cima de
    /// um marcador, segue o próprio marcador, que pode andar e tem que ser pisado.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoDestinoDoMapaMs = 250;
        private const float MudouOWaypointM = 1f;

        /// <summary>O jogo apaga o waypoint sozinho na chegada. Mais longe que isso, foi tirado de propósito.</summary>
        private const float PertoDoWaypointM = 50f;

        private readonly Intervalo _intervaloDoDestinoDoMapa = new Intervalo(IntervaloDoDestinoDoMapaMs);
        private bool _leuWaypoint;
        private Vector3? _waypointVisto;

        /// <summary>O marcador seguido porque o waypoint foi posto em cima dele.</summary>
        private Blip _marcadorDoMapa;

        private void TickDestinoDoMapa()
        {
            // Com o mapa aberto o jogador ainda está escolhendo: vale o que ficou quando ele fechar.
            if (Game.IsPaused || TeleporteDoJogador.EmAndamento || !_intervaloDoDestinoDoMapa.Passou(Relogio.Agora))
                return;

            Vector3? antes = _waypointVisto;
            _waypointVisto = Game.IsWaypointActive ? World.WaypointPosition : (Vector3?)null;
            if (!_leuWaypoint)
            {
                // O que já estava no mapa quando o mod carregou não foi marcado agora.
                _leuWaypoint = true;
                return;
            }

            if (_waypointVisto == null)
            {
                if (antes != null)
                    LargarMarcadorDoMapa(antes.Value);
                return;
            }

            if (antes == null || Geometria.Distancia2D(antes.Value, _waypointVisto.Value) > MudouOWaypointM)
                SeguirODoMapa(_waypointVisto.Value);
        }

        private void SeguirODoMapa(Vector3 waypoint)
        {
            bool jaEstaLa = Geometria.Distancia2D(Game.Player.Character.Position, waypoint) <= DistanciaDeChegadaNoWaypoint;
            if (jaEstaLa || (SeguindoMarcador() && EstaEmCima(_marcadorSeguido, waypoint)))
                return;

            if (Game.IsMissionActive && _bipeEhDoObjetivo)
            {
                Fala.Pedir(Texto.De("Em missão, o bipe continua no objetivo."));
                return;
            }

            Blip marcador = LerMarcadoresPorDistancia().Find(m => EstaEmCima(m, waypoint));
            if (marcador == null)
            {
                SeguirWaypoint();
                return;
            }

            _waypointDoMarcador = waypoint;
            _marcadorDoMapa = marcador;
            SeguirMarcador(marcador, NomeDoMarcador(marcador));
            Fala.Pedir(Texto.De("Seguindo {0}. {1}.", _nomeDoMarcadorSeguido, DescreverRumo(marcador.Position)));
        }

        /// <summary>O jogador tirou o destino do mapa: o marcador que estava embaixo dele também deixa de ser o alvo.</summary>
        private void LargarMarcadorDoMapa(Vector3 waypoint)
        {
            bool eraEle = SeguindoMarcador() && _marcadorSeguido == _marcadorDoMapa && !_bipeEhDoObjetivo;
            if (!eraEle || EstaPertoDe(waypoint))
                return;

            PararDeSeguir();
            Fala.Pedir(Texto.De("Waypoint removido. Bipe desligado."));
        }

        private void SeguirWaypoint()
        {
            PararDeSeguir();
            Tons.TentarDeNovo();
            _alvo = TipoDeAlvo.Waypoint;
            _proximoBipeDoAlvo = 0;
            Fala.Pedir(Texto.De("Seguindo o waypoint. {0}.", DescreverRumo(World.WaypointPosition)));
        }

        private static bool EstaPertoDe(Vector3 waypoint) =>
            Geometria.Distancia2D(Game.Player.Character.Position, waypoint) <= PertoDoWaypointM;

        private static bool EstaEmCima(Blip marcador, Vector3 waypoint) =>
            Geometria.Distancia2D(marcador.Position, waypoint) <= MesmoWaypoint;
    }
}

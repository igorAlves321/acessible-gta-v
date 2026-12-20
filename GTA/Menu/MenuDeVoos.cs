using System.Collections.Generic;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Menu "Voos": voar até o waypoint, táxi de helicóptero, as rotas entre as pistas, quem pilota, a situação e cancelar.</summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDeVoos()
        {
            var itens = new List<ItemDeMenu>
            {
                ItemDeMenu.Comando("Voar até o waypoint", PedirVooAteOWaypoint, DescreverVooAteOWaypoint),
                ItemDeMenu.Comando("Táxi de helicóptero até o waypoint", PedirTaxiDeHelicoptero, DescreverWaypointDoTaxi),
                new ItemDeMenu("Situação do voo", SituacaoDoVoo),
                ItemDeMenu.Comando("Cancelar voo", CancelarVoo),
                ItemDeMenu.Comando("Quem pilota o avião", TrocarQuemPilota, LerQuemPilota),
            };

            for (int origem = 0; origem < _pistas.Quantas; origem++)
            {
                for (int destino = 0; destino < _pistas.Quantas; destino++)
                {
                    if (origem != destino)
                        itens.Add(ItemDeRota(origem, destino));
                }
            }

            return new MenuFalado("Voos", itens.ToArray());
        }

        private ItemDeMenu ItemDeRota(int origem, int destino)
        {
            return ItemDeMenu.Comando(
                () => Texto.De("De {0} pra {1}", Texto.De(_pistas.Nome(origem)), Texto.De(_pistas.Nome(destino))),
                () => PedirVooEntrePistas(origem, destino),
                () => DescreverRota(origem, destino));
        }

        /// <summary>A distância do voo, ou por que ele não está disponível.</summary>
        private string DescreverRota(int origem, int destino)
        {
            if (!_pistas.Pronto)
                return Texto.De("conferindo as pistas");

            Pista de = _pistas.Conferida(origem);
            Pista ate = _pistas.Conferida(destino);
            if (de == null || ate == null)
                return _pistas.DeuErro ? Texto.De("erro ao conferir as pistas") : Texto.De("indisponível");

            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(de.Meio, ate.Meio));
        }

        /// <summary>De qual pista pra qual o voo iria agora, ou por que não iria.</summary>
        private string DescreverVooAteOWaypoint()
        {
            Vector3? waypoint = LerWaypoint();
            if (waypoint == null)
                return Texto.De("sem waypoint");
            if (!_pistas.Pronto)
                return Texto.De("conferindo as pistas");

            (Pista origem, Pista destino) = PistasDoVooAte(waypoint.Value);
            if (origem == null)
                return _pistas.DeuErro ? Texto.De("erro ao conferir as pistas") : Texto.De("indisponível");

            return origem.Nome == destino.Nome
                ? Texto.De("mesma pista nas duas pontas")
                : Texto.De("de {0} pra {1}", origem.NomeFalado, destino.NomeFalado);
        }

        private static string DescreverWaypointDoTaxi()
        {
            Vector3? waypoint = LerWaypoint();
            return waypoint == null ? Texto.De("sem waypoint") : DescreverRumo(waypoint.Value);
        }

        private string LerQuemPilota() => _config.Voos.JogadorPilota ? Texto.De("você") : Texto.De("piloto do jogo");

        private void TrocarQuemPilota()
        {
            _config.Voos.JogadorPilota = !_config.Voos.JogadorPilota;
            _config.Salvar();
            Fala.Pedir(Texto.De("Quem pilota o avião") + ": " + LerQuemPilota() + ". " + Texto.De("Vale pro próximo voo."));
        }
    }
}

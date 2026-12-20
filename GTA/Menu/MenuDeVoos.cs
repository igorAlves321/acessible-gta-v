using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>Menu "Voos": as rotas entre as pistas, quem pilota, a situação e cancelar.</summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDeVoos()
        {
            var itens = new List<ItemDeMenu>
            {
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
                return Texto.De("indisponível");

            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(de.Meio, ate.Meio));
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

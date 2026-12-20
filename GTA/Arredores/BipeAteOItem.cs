using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Bipe que guia até o item de pegar mais perto: no lado do fone em que ele
    /// está, mais grave quando ele fica pra trás, e mais rápido conforme chega.
    /// A 2 metros diz o item ("Colete aqui."). Para sozinho quando o item some
    /// (foi pego) ou fica longe demais.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaBuscaDoItemGuiadoMs = 500;

        private readonly Intervalo _buscaDoItemGuiado = new Intervalo(IntervaloDaBuscaDoItemGuiadoMs);
        private readonly GuiaAteOItem _guiaAteOItem = new GuiaAteOItem();
        private Prop _itemGuiado;

        private void TickBipeAteOItem()
        {
            if (!_config.Arredores.GuiarAteItem)
            {
                PararBipeAteOItem();
                return;
            }

            Ped eu = Game.Player.Character;
            int agora = Game.GameTime;
            if (_buscaDoItemGuiado.Passou(agora))
                _itemGuiado = ItensNoChao.MaisPerto(eu.Position, GuiaAteOItem.Alcance);

            // Item pego some do mundo entre uma busca e outra: o bipe não pode continuar apontando pra ele.
            if (_itemGuiado == null || !_itemGuiado.Exists())
            {
                PararBipeAteOItem();
                return;
            }

            float distancia = Geometria.Distancia2D(eu.Position, _itemGuiado.Position);
            switch (_guiaAteOItem.Seguir(_itemGuiado.Handle, distancia, agora))
            {
                case PassoDoGuia.Bipe:
                    Geometria.LadoDoAlvo(eu, _itemGuiado.Position, out float frente, out float direita);
                    TocarBipeDoItem(direita, frente < 0f);
                    break;
                case PassoDoGuia.Chegou:
                    Fala.Pedir(Texto.De("{0} aqui.", NomeDoItem(_itemGuiado)));
                    break;
            }
        }

        private void PararBipeAteOItem()
        {
            _itemGuiado = null;
            _guiaAteOItem.Esquecer();
        }

        /// <summary>"Colete", "Pistola"... ou "Item" se o mod não reconhece.</summary>
        private static string NomeDoItem(Prop item)
        {
            return ArmasNoChao.Nome(item) ?? ItensNoChao.Nome(item) ?? Texto.De("Item");
        }
    }
}

using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Bipe que guia até o item de pegar mais perto: no lado do fone em que ele
    /// está, mais grave quando ele fica pra trás, e mais rápido conforme chega.
    /// A 2 metros diz o item ("Colete aqui."). Para sozinho quando o item some
    /// (foi pego) ou fica longe demais. Com o bipe do objetivo tocando, ou com o piloto
    /// ligado, não bipa: só diz o item.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaBuscaDoItemGuiadoMs = 500;

        // Trocar de item a cada passo deixaria o bipe pulando de lado: outro só vence se estiver bem mais perto.
        private const float VantagemPraTrocarDeItem = 3f; // metros

        /// <summary>Mais que isso de diferença de altura, em metros, o item está em outro andar.</summary>
        private const float AlturaDoMesmoAndar = 1.5f;

        private readonly Intervalo _buscaDoItemGuiado = new Intervalo(IntervaloDaBuscaDoItemGuiadoMs);
        private readonly GuiaAteOItem _guiaAteOItem = new GuiaAteOItem();
        private Prop _itemGuiado;

        private void TickBipeAteOItem()
        {
            bool bipa = AvisoToca(AvisoCalavel.BipeDoItem, _config.Arredores.GuiarAteItem) && !EstaSeguindoAlvo;
            if (!_config.Arredores.GuiarAteItem)
            {
                PararBipeAteOItem();
                return;
            }

            Ped eu = Game.Player.Character;
            int agora = Game.GameTime;
            if (_buscaDoItemGuiado.Passou(agora))
                _itemGuiado = EscolherItemGuiado(eu.Position);

            // Item pego some do mundo entre uma busca e outra: o bipe não pode continuar apontando pra ele.
            if (_itemGuiado == null || !_itemGuiado.Exists())
            {
                PararBipeAteOItem();
                return;
            }

            Vector3 item = _itemGuiado.Position;
            float distancia = Geometria.Distancia2D(eu.Position, item);
            bool mesmaAltura = Math.Abs(item.Z - Corpo.AlturaDosPes(eu)) <= AlturaDoMesmoAndar;
            switch (_guiaAteOItem.Seguir(_itemGuiado.Handle, distancia, mesmaAltura, agora))
            {
                case PassoDoGuia.Bipe when bipa:
                    Geometria.LadoDoAlvo(eu, _itemGuiado.Position, out float frente, out float direita);
                    BipeDoItem.Tocar(frente < 0f, direita, _config.Arredores.VolumeDosTons);
                    break;
                case PassoDoGuia.Chegou:
                    Fala.Pedir(Texto.De("{0} aqui.", NomeDoItem(_itemGuiado)));
                    break;
            }
        }

        /// <summary>Fica com o item de agora enquanto ele existe e está no alcance, a não ser que outro esteja bem mais perto.</summary>
        private Prop EscolherItemGuiado(Vector3 aqui)
        {
            Prop maisPerto = ItensNoChao.MaisPerto(aqui, GuiaAteOItem.Alcance);
            if (_itemGuiado == null || !_itemGuiado.Exists() || maisPerto == null)
                return maisPerto;

            float atual = Geometria.Distancia2D(aqui, _itemGuiado.Position);
            if (atual > GuiaAteOItem.Alcance)
                return maisPerto;

            return Geometria.Distancia2D(aqui, maisPerto.Position) < atual - VantagemPraTrocarDeItem
                ? maisPerto
                : _itemGuiado;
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

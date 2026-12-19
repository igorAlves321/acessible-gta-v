using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Leva pro waypoint, pro marcador ou pro lugar mais perto de cada tipo.</summary>
    public static class MenuDeTeleporte
    {
        /// <param name="lerMarcador">O marcador que o jogador segue ou o mais perto, ou null.</param>
        public static MenuFalado Criar(Teleporte teleporte, Func<Blip> lerMarcador)
        {
            var itens = new List<ItemDeMenu>
            {
                ItemDeMenu.Comando("Ir pro waypoint", () => IrProWaypoint(teleporte), DescreverWaypoint),
                ItemDeMenu.Comando("Ir pro marcador", () => IrProMarcador(teleporte, lerMarcador()),
                    () => DescreverMarcador(lerMarcador())),
            };

            foreach (TipoDeLugar tipo in LugaresUteis.Tipos)
                itens.Add(ItemDeLugar(teleporte, tipo));

            return new MenuFalado("Teleporte", itens.ToArray());
        }

        private static ItemDeMenu ItemDeLugar(Teleporte teleporte, TipoDeLugar tipo)
        {
            return ItemDeMenu.Comando(tipo.Nome, () => IrProLugar(teleporte, tipo), () =>
            {
                Blip lugar = LugaresUteis.MaisPerto(tipo);
                return lugar == null ? "nenhum no mapa agora" : ModPrincipal.DescreverRumo(lugar.Position);
            });
        }

        private static void IrProLugar(Teleporte teleporte, TipoDeLugar tipo)
        {
            Blip lugar = LugaresUteis.MaisPerto(tipo);
            if (lugar == null)
                Fala.Pedir(tipo.Nome + ": nenhum no mapa agora.");
            else
                teleporte.Iniciar(new DestinoDeTeleporte(tipo.Nome, lugar.Position, true, false));
        }

        private static void IrProWaypoint(Teleporte teleporte)
        {
            if (Game.IsWaypointActive)
                teleporte.Iniciar(new DestinoDeTeleporte("waypoint", World.WaypointPosition, false, false));
            else
                Fala.Pedir("Nenhum waypoint marcado.");
        }

        private static void IrProMarcador(Teleporte teleporte, Blip marcador)
        {
            if (marcador == null)
                Fala.Pedir("Nenhum marcador no mapa.");
            else
                teleporte.Iniciar(new DestinoDeTeleporte(
                    ModPrincipal.NomeDoMarcador(marcador), marcador.Position, true, true));
        }

        private static string DescreverWaypoint()
        {
            return Game.IsWaypointActive ? ModPrincipal.DescreverRumo(World.WaypointPosition) : "nenhum marcado";
        }

        private static string DescreverMarcador(Blip marcador)
        {
            return marcador == null
                ? "nenhum no mapa"
                : ModPrincipal.NomeDoMarcador(marcador) + ", " + ModPrincipal.DescreverRumo(marcador.Position);
        }
    }
}

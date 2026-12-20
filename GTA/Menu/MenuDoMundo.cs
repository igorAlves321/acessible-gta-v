using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O que está em volta: lugar, hora e clima.</summary>
    public static class MenuDoMundo
    {
        public static MenuFalado Criar() => new MenuFalado("Mundo",
            new ItemDeMenu("Lugar", () => ModPrincipal.DescreverLugar(Game.Player.Character.Position)),
            new ItemDeMenu("Virado para", () => Bussola.PontoCardeal(Game.Player.Character.ForwardVector)),
            new ItemDeMenu("Hora", ModPrincipal.HoraDoJogo),
            new ItemDeMenu("Data", ModPrincipal.DataDoJogo),
            new ItemDeMenu("Clima", () => TextoDoClima.De(World.Weather)),
            new ItemDeMenu("Próximo clima", () => TextoDoClima.De(World.NextWeather)),
            new ItemDeMenu("Quadros por segundo", QuadrosPorSegundo));

        // De 5 em 5: acompanhado, o número exato mudaria a cada leitura sem dizer nada de útil.
        private const int PassoDosQuadros = 5;

        private static string QuadrosPorSegundo()
        {
            return ((int)Math.Round(Game.FPS / PassoDosQuadros) * PassoDosQuadros).ToString();
        }
    }
}

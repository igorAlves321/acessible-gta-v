using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O que está em volta: lugar, hora e clima, e as opções dos avisos de rua, bairro e rumo.</summary>
    public static class MenuDoMundo
    {
        public static MenuFalado Criar() => new MenuFalado("Mundo",
            new ItemDeMenu("Lugar", () => ModPrincipal.DescreverLugar(Game.Player.Character.Position)),
            new ItemDeMenu("Virado para", () => Bussola.PontoCardeal(Game.Player.Character.ForwardVector)),
            new ItemDeMenu("Hora", ModPrincipal.HoraDoJogo),
            new ItemDeMenu("Data", ModPrincipal.DataDoJogo),
            new ItemDeMenu("Clima", () => TextoDoClima.De(World.Weather)),
            new ItemDeMenu("Próximo clima", () => TextoDoClima.De(World.NextWeather)),
            new ItemDeMenu("Quadros por segundo", QuadrosPorSegundo),
            OpcaoSalva.Criar("Avisar rua nova", () => Avisos.AvisarRuaNova, valor => Avisos.AvisarRuaNova = valor),
            OpcaoSalva.Criar("Avisar bairro novo", () => Avisos.AvisarBairroNovo, valor => Avisos.AvisarBairroNovo = valor),
            OpcaoSalva.Criar("Avisar rumo novo", () => Avisos.AvisarRumoNovo, valor => Avisos.AvisarRumoNovo = valor),
            OpcaoSalva.Criar("Avisar área restrita", () => Avisos.AvisarAreaRestrita, valor => Avisos.AvisarAreaRestrita = valor));

        private static ConfiguracaoDosAvisosDoMundo Avisos => Configuracao.Atual.AvisosDoMundo;

        // De 5 em 5: acompanhado, o número exato mudaria a cada leitura sem dizer nada de útil.
        private const int PassoDosQuadros = 5;

        private static string QuadrosPorSegundo()
        {
            return ((int)Math.Round(Game.FPS / PassoDosQuadros) * PassoDosQuadros).ToString();
        }
    }
}

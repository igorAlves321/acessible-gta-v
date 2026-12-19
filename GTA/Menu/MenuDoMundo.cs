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
            new ItemDeMenu("Clima", () => NomeDoClima(World.Weather)),
            new ItemDeMenu("Próximo clima", () => NomeDoClima(World.NextWeather)));

        private static string NomeDoClima(Weather clima)
        {
            switch (clima)
            {
                case Weather.ExtraSunny: return "sol forte";
                case Weather.Clear: return "céu limpo";
                case Weather.Clouds: return "algumas nuvens";
                case Weather.Smog: return "poluição no ar";
                case Weather.Foggy: return "neblina";
                case Weather.Overcast: return "nublado";
                case Weather.Raining: return "chuva";
                case Weather.ThunderStorm: return "tempestade com raios";
                case Weather.Clearing: return "chuva passando";
                case Weather.Snowing: return "neve";
                case Weather.Blizzard: return "nevasca";
                case Weather.Snowlight: return "neve fraca";
                case Weather.Christmas: return "neve de Natal";
                case Weather.Halloween: return "clima de Halloween";
                default: return "desconhecido";
            }
        }
    }
}

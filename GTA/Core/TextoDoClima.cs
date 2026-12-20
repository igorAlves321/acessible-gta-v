using GTA;

namespace GtaAcessivel
{
    /// <summary>O clima do jogo em palavras ("chuva", "céu limpo").</summary>
    public static class TextoDoClima
    {
        public static string De(Weather clima)
        {
            switch (clima)
            {
                case Weather.ExtraSunny: return Texto.De("sol forte");
                case Weather.Clear: return Texto.De("céu limpo");
                case Weather.Clouds: return Texto.De("algumas nuvens");
                case Weather.Smog: return Texto.De("poluição no ar");
                case Weather.Foggy: return Texto.De("neblina");
                case Weather.Overcast: return Texto.De("nublado");
                case Weather.Raining: return Texto.De("chuva");
                case Weather.ThunderStorm: return Texto.De("tempestade com raios");
                case Weather.Clearing: return Texto.De("chuva passando");
                case Weather.Snowing: return Texto.De("neve");
                case Weather.Blizzard: return Texto.De("nevasca");
                case Weather.Snowlight: return Texto.De("neve fraca");
                case Weather.Christmas: return Texto.De("neve de Natal");
                case Weather.Halloween: return Texto.De("clima de Halloween");
                default: return Texto.De("desconhecido");
            }
        }
    }
}

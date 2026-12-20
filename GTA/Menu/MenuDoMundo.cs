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
            new ItemDeMenu("Clima", () => NomeDoClima(World.Weather)),
            new ItemDeMenu("Próximo clima", () => NomeDoClima(World.NextWeather)),
            new ItemDeMenu("Quadros por segundo", QuadrosPorSegundo),
            Opcao("Avisar rua nova", () => Avisos.AvisarRuaNova, valor => Avisos.AvisarRuaNova = valor),
            Opcao("Avisar bairro novo", () => Avisos.AvisarBairroNovo, valor => Avisos.AvisarBairroNovo = valor),
            Opcao("Avisar rumo novo", () => Avisos.AvisarRumoNovo, valor => Avisos.AvisarRumoNovo = valor),
            Opcao("Avisar área restrita", () => Avisos.AvisarAreaRestrita, valor => Avisos.AvisarAreaRestrita = valor));

        private static ConfiguracaoDosAvisosDoMundo Avisos => Configuracao.Atual.AvisosDoMundo;

        /// <summary>Opção que fica salva no gtaAcessivel.json.</summary>
        private static ItemDeMenu Opcao(string nome, Func<bool> ler, Action<bool> mudar)
        {
            return ItemDeMenu.Opcao(nome, ler, ligado =>
            {
                mudar(ligado);
                Configuracao.Atual.Salvar();
            });
        }

        // De 5 em 5: acompanhado, o número exato mudaria a cada leitura sem dizer nada de útil.
        private const int PassoDosQuadros = 5;

        private static string QuadrosPorSegundo()
        {
            return ((int)Math.Round(Game.FPS / PassoDosQuadros) * PassoDosQuadros).ToString();
        }

        private static string NomeDoClima(Weather clima)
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

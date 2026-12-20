using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Escolha do idioma da fala, no menu do mod. A escolha vai pro arquivo de
    /// configuração, como as outras opções do menu.
    /// </summary>
    public partial class ModPrincipal
    {
        // Pelo número que o jogo dá ao idioma (GET_CURRENT_LANGUAGE): 0 inglês, 1 francês,
        // 2 alemão, 3 italiano, 4 espanhol, 5 português do Brasil, 6 polonês, 7 russo,
        // 8 coreano, 9 chinês tradicional, 10 japonês, 11 espanhol do México, 12 chinês simplificado.
        private static readonly string[] CodigoPorIdiomaDoJogo =
        {
            "en", "fr", "de", "it", "es", "pt", "pl", "ru", "ko", "zh", "ja", "es", "zh",
        };

        /// <summary>O idioma em que o jogo está, como código ("pt"), ou null se o número é novo.</summary>
        private static string CodigoDoIdiomaDoJogo()
        {
            int numero = (int)Game.Language;
            return numero >= 0 && numero < CodigoPorIdiomaDoJogo.Length ? CodigoPorIdiomaDoJogo[numero] : null;
        }

        /// <summary>
        /// No automático, o jogo pode só dizer o idioma depois de carregar: confere de novo
        /// e troca se mudou, antes do aviso de carregado.
        /// </summary>
        private void ConferirIdiomaDoJogo()
        {
            if (!Idioma.EhAutomatico(_config.Idioma))
                return;

            string doJogo = CodigoDoIdiomaDoJogo();
            if (doJogo != null && doJogo != Idioma.Atual && Idioma.Disponiveis().Contains(doJogo))
                AplicarIdioma(_config.Idioma);
        }

        private MenuFalado CriarMenuDoIdioma() => new MenuFalado("Idioma",
            ItemDeMenu.Comando("Idioma da fala", TrocarDeIdioma, DescreverIdioma));

        /// <summary>Passa pelo automático e por cada idioma que o mod tem, e fala já no novo.</summary>
        private void TrocarDeIdioma()
        {
            var escolhas = new List<string> { Idioma.Automatico };
            escolhas.AddRange(Idioma.Disponiveis());

            int atual = Idioma.EhAutomatico(_config.Idioma)
                ? 0
                : escolhas.FindIndex(e => string.Equals(e, _config.Idioma.Trim(), StringComparison.OrdinalIgnoreCase));
            _config.Idioma = escolhas[(atual + 1) % escolhas.Count];
            AplicarIdioma(_config.Idioma);
            _config.Salvar();

            Fala.Pedir(Texto.De("Idioma da fala") + ": " + DescreverIdioma() + ".");
        }

        private string DescreverIdioma()
        {
            return Idioma.EhAutomatico(_config.Idioma) ? Texto.De("automático, {0}", Idioma.Nome) : Idioma.Nome;
        }

        /// <summary>False se o mod não tem o idioma pedido. Nesse caso fala no idioma reserva.</summary>
        private bool AplicarIdioma(string escolha)
        {
            bool existe = Idioma.Definir(escolha);

            // Sem isto, todo item acompanhado seria falado de novo só por ter mudado de idioma.
            _acompanhamento.Reler();
            return existe;
        }
    }
}

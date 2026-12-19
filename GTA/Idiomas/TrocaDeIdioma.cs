using System;
using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Escolha do idioma da fala, no menu do mod. A escolha vai pro arquivo de
    /// configuração, como as outras opções do menu.
    /// </summary>
    public partial class ModPrincipal
    {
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

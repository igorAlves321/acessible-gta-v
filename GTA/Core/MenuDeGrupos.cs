using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu falado de dois níveis: a lista de grupos e, ao abrir um, os itens dele,
    /// com um item de voltar no fim, que devolve pro grupo que estava aberto.
    /// Quem usa monta os itens de cada grupo e chama Mostrar.
    /// </summary>
    public sealed class MenuDeGrupos
    {
        private readonly IReadOnlyList<ItemDeMenu> _grupos;
        private readonly string _nomeDoVoltar;
        private readonly string _falaAoVoltar;
        private int _grupoAberto;

        /// <param name="titulo">Em português, como os textos abaixo. São traduzidos na hora de falar.</param>
        /// <param name="grupos">Os itens do primeiro nível, um por grupo, na ordem dos índices.</param>
        /// <param name="nomeDoVoltar">O último item de cada grupo ("Voltar às categorias").</param>
        /// <param name="falaAoVoltar">Dito antes do item atual, ao voltar ("Categorias.").</param>
        public MenuDeGrupos(string titulo, IReadOnlyList<ItemDeMenu> grupos, string nomeDoVoltar, string falaAoVoltar)
        {
            _grupos = grupos;
            _nomeDoVoltar = nomeDoVoltar;
            _falaAoVoltar = falaAoVoltar;
            Menu = new MenuFalado(titulo, new List<ItemDeMenu>(grupos).ToArray());
        }

        public MenuFalado Menu { get; }

        /// <summary>Troca pros itens de um grupo e fala o cabeçalho e o primeiro item.</summary>
        /// <param name="grupo">Índice do grupo em grupos, pra voltar pra ele.</param>
        /// <param name="cabecalho">Já traduzido, sem ponto final ("Motos, 12 modelos").</param>
        public void Mostrar(int grupo, List<ItemDeMenu> itens, string cabecalho)
        {
            _grupoAberto = grupo;
            itens.Add(ItemDeMenu.Comando(_nomeDoVoltar, Voltar));
            Menu.TrocarItens(itens);
            Fala.Pedir(cabecalho + ". " + Menu.DescreverItemAtual());
        }

        private void Voltar()
        {
            Menu.TrocarItens(_grupos, _grupoAberto);
            Fala.Pedir(Texto.De(_falaAoVoltar) + " " + Menu.DescreverItemAtual());
        }
    }
}

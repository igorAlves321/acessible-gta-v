using System;
using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Uma linha de menu. Pode ser um valor lido na hora ("Vida: 85%"), que dá pra
    /// acompanhar, ou um comando, que faz algo ao ser escolhido.
    /// </summary>
    public sealed class ItemDeMenu
    {
        private readonly Func<string> _lerValor;
        private readonly Action _aoEscolher;

        /// <summary>Item que só informa um valor.</summary>
        public ItemDeMenu(string nome, Func<string> lerValor) : this(nome, lerValor, null)
        {
        }

        private ItemDeMenu(string nome, Func<string> lerValor, Action aoEscolher)
        {
            Nome = nome;
            _lerValor = lerValor;
            _aoEscolher = aoEscolher;
        }

        /// <summary>
        /// Item que faz algo. Quem fala o resultado é a própria ação. O valor é
        /// opcional, pra mostrar o estado atual ("Seguranças: 2").
        /// </summary>
        public static ItemDeMenu Comando(string nome, Action aoEscolher, Func<string> lerValor = null)
        {
            return new ItemDeMenu(nome, lerValor, aoEscolher);
        }

        public string Nome { get; }

        public bool EhComando => _aoEscolher != null;

        public string Descrever() => _lerValor == null ? Nome : Nome + ": " + _lerValor();

        public void Escolher() => _aoEscolher();
    }

    /// <summary>Menu que só existe na fala. Dá a volta no fim e lembra onde você parou.</summary>
    public sealed class MenuFalado
    {
        private IReadOnlyList<ItemDeMenu> _itens;
        private int _indice;

        public MenuFalado(string titulo, params ItemDeMenu[] itens)
        {
            Titulo = titulo;
            _itens = itens;
        }

        public string Titulo { get; }

        public ItemDeMenu ItemAtual => _itens[_indice];

        /// <summary>Põe outra lista no lugar, pra menu de vários níveis. A lista não pode ser vazia.</summary>
        public void TrocarItens(IReadOnlyList<ItemDeMenu> itens, int indice = 0)
        {
            if (itens.Count == 0)
                throw new ArgumentException("Menu sem itens.", nameof(itens));

            _itens = itens;
            _indice = Numeros.Limitar(indice, 0, itens.Count - 1);
        }

        public void Andar(int passo) => _indice = Numeros.AndarEmCirculo(_indice, passo, _itens.Count);

        /// <summary>O item e, no fim, a posição dele, que dá pra cortar apertando outra tecla.</summary>
        public string DescreverItemAtual()
        {
            return ItemAtual.Descrever() + ". " + (_indice + 1) + " de " + _itens.Count + ".";
        }
    }
}

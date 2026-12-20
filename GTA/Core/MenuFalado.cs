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
        private readonly Func<string> _lerNome;
        private readonly Func<string> _lerValor;
        private readonly Action _aoEscolher;

        /// <summary>Item que só informa um valor.</summary>
        /// <param name="nome">Em português. É traduzido na hora de falar.</param>
        public ItemDeMenu(string nome, Func<string> lerValor) : this(() => Texto.De(nome), lerValor, null)
        {
        }

        private ItemDeMenu(Func<string> lerNome, Func<string> lerValor, Action aoEscolher)
        {
            _lerNome = lerNome;
            _lerValor = lerValor;
            _aoEscolher = aoEscolher;
        }

        /// <summary>
        /// Item que faz algo. Quem fala o resultado é a própria ação. O valor é
        /// opcional, pra mostrar o estado atual ("Seguranças: 2").
        /// </summary>
        /// <param name="nome">Em português. É traduzido na hora de falar.</param>
        public static ItemDeMenu Comando(string nome, Action aoEscolher, Func<string> lerValor = null)
        {
            return new ItemDeMenu(() => Texto.De(nome), lerValor, aoEscolher);
        }

        /// <summary>Comando com um nome que já vem pronto pra falar, como o de um veículo do jogo.</summary>
        public static ItemDeMenu Comando(Func<string> lerNome, Action aoEscolher, Func<string> lerValor = null)
        {
            return new ItemDeMenu(lerNome, lerValor, aoEscolher);
        }

        /// <summary>
        /// Opção de ligar e desligar. No foco já diz "Nome: ligado"; escolher inverte
        /// e fala "Nome: desligado.". Quem salva a escolha é o <paramref name="mudar"/>.
        /// </summary>
        /// <param name="nome">Em português. É traduzido na hora de falar.</param>
        /// <param name="lembrete">Texto já traduzido dito depois do estado novo, ou vazio. Pode ser null.</param>
        public static ItemDeMenu Opcao(string nome, Func<bool> ler, Action<bool> mudar, Func<string> lembrete = null)
        {
            string Estado() => TextoDeEstado.LigadoOuDesligado(ler());

            return Comando(nome, () =>
            {
                mudar(!ler());
                string depois = lembrete?.Invoke();
                Fala.Pedir(Texto.De(nome) + ": " + Estado() + "." + (string.IsNullOrEmpty(depois) ? "" : " " + depois));
            }, Estado);
        }

        /// <summary>
        /// Opção de lista. No foco já diz "Nome: valor"; escolher passa pro valor
        /// seguinte (depois do último, volta pro primeiro) e fala o novo. Quem salva
        /// a escolha é o <paramref name="mudar"/>.
        /// </summary>
        /// <param name="nome">Em português. É traduzido na hora de falar.</param>
        /// <param name="falar">O valor em palavras, já traduzido.</param>
        /// <param name="lembrete">Texto já traduzido dito depois do valor novo, ou vazio. Pode ser null.</param>
        public static ItemDeMenu Escolha<T>(string nome, Func<T> ler, Action<T> mudar, Func<T, string> falar,
            Func<string> lembrete = null) where T : struct, Enum
        {
            return OpcaoQueAvanca(nome, () =>
            {
                var valores = (T[])Enum.GetValues(typeof(T));
                int atual = Array.IndexOf(valores, ler());
                mudar(valores[Numeros.AndarEmCirculo(atual, 1, valores.Length)]);
            }, () => falar(ler()), lembrete);
        }

        /// <summary>
        /// Opção de valores em passos ("Raio das listas: 25 metros"). Escolher passa pro
        /// primeiro valor maior que o de agora; depois do maior, volta pro menor. Um valor
        /// gravado fora da lista (mudado no arquivo) também anda pro passo seguinte.
        /// </summary>
        /// <param name="nome">Em português. É traduzido na hora de falar.</param>
        /// <param name="passos">Do menor pro maior.</param>
        /// <param name="falar">O valor em palavras, já traduzido.</param>
        /// <param name="lembrete">Texto já traduzido dito depois do valor novo, ou vazio. Pode ser null.</param>
        public static ItemDeMenu Escolha<T>(string nome, Func<T> ler, Action<T> mudar, T[] passos, Func<T, string> falar,
            Func<string> lembrete = null) where T : struct, IComparable<T>
        {
            if (passos.Length == 0)
                throw new ArgumentException("Opção sem valores.", nameof(passos));

            return OpcaoQueAvanca(nome, () => mudar(PassoSeguinte(passos, ler())), () => falar(ler()), lembrete);
        }

        /// <summary>Comando que avança o valor, fala "Nome: valor." e o lembrete; no foco, diz o valor.</summary>
        private static ItemDeMenu OpcaoQueAvanca(string nome, Action andar, Func<string> lerTexto, Func<string> lembrete)
        {
            return Comando(nome, () =>
            {
                andar();
                string depois = lembrete?.Invoke();
                Fala.Pedir(Texto.De(nome) + ": " + lerTexto() + "." + (string.IsNullOrEmpty(depois) ? "" : " " + depois));
            }, lerTexto);
        }

        private static T PassoSeguinte<T>(T[] passos, T atual) where T : IComparable<T>
        {
            foreach (T passo in passos)
            {
                if (passo.CompareTo(atual) > 0)
                    return passo;
            }

            return passos[0];
        }

        public string Nome => _lerNome();

        public bool EhComando => _aoEscolher != null;

        public string Descrever() => _lerValor == null ? Nome : Nome + ": " + _lerValor();

        public void Escolher() => _aoEscolher();
    }

    /// <summary>Menu que só existe na fala. Dá a volta no fim e lembra onde você parou.</summary>
    public sealed class MenuFalado
    {
        private readonly string _titulo;
        private IReadOnlyList<ItemDeMenu> _itens;
        private int _indice;

        /// <param name="titulo">Em português. É traduzido na hora de falar.</param>
        /// <param name="itens">Pelo menos um: menu vazio não tem o que falar no foco.</param>
        public MenuFalado(string titulo, params ItemDeMenu[] itens)
        {
            if (itens == null || itens.Length == 0)
                throw new ArgumentException("O menu \"" + titulo + "\" foi criado sem itens.", nameof(itens));

            _titulo = titulo;
            _itens = itens;
        }

        public string Titulo => Texto.De(_titulo);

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
            return ItemAtual.Descrever() + ". " + Texto.De("{0} de {1}", _indice + 1, _itens.Count) + ".";
        }
    }
}

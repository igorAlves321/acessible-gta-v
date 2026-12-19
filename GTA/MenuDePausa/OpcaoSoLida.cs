using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Uma opção em que o mod lê só o que está gravado, ou nem isso. O jogo pode
    /// recusar ou pular valores nela, então o mod não conta os toques: diria um
    /// valor que não está na tela.
    /// </summary>
    internal sealed class OpcaoSoLida : OpcaoDoMenu
    {
        private const string ValorSemLeitura = "O valor desta opção eu não consigo ler.";

        private readonly Func<string> _ler;
        private readonly string _semValor;

        /// <param name="ler">O valor gravado, já traduzido, ou null.</param>
        /// <param name="ehBarra">Numa barra, o Enter do jogo não muda nada.</param>
        /// <param name="semValor">O que dizer quando o jogador mexe e não há valor pra falar.</param>
        public OpcaoSoLida(string nome, Func<string> ler = null, bool ehBarra = false, string semValor = ValorSemLeitura)
            : base(nome)
        {
            _ler = ler;
            EhBarra = ehBarra;
            _semValor = semValor;
        }

        public override bool EhBarra { get; }

        /// <summary>A resposta a um toque nela. O valor novo só aparece quando o jogo grava.</summary>
        public string AoMexer()
        {
            string gravado = TextoGravado();
            return gravado == null
                ? Texto.De(_semValor)
                : Texto.De("O valor novo eu só leio depois que o jogo gravar. Gravado agora: {0}.", gravado);
        }

        public override string TextoGravado() => _ler?.Invoke();
    }
}

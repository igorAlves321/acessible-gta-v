namespace GtaAcessivel
{
    /// <summary>Uma opção das configurações do jogo: o nome e o valor que o jogo já gravou.</summary>
    internal abstract class OpcaoDoMenu
    {
        private readonly string _nome;

        protected OpcaoDoMenu(string nome)
        {
            _nome = nome;
        }

        public string Nome => Texto.De(_nome);

        /// <summary>Numa barra, o Enter do jogo não faz nada. Numa lista, ele avança.</summary>
        public virtual bool EhBarra => false;

        /// <summary>O valor gravado como se fala, ou null se não dá pra saber.</summary>
        public abstract string TextoGravado();
    }
}

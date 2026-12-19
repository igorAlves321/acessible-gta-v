namespace GtaAcessivel
{
    /// <summary>O que está do lado direito de uma categoria do menu, fora as configurações.</summary>
    internal abstract class ConteudoDoMenu
    {
        /// <summary>O que dizer depois do nome da categoria, ou null.</summary>
        public virtual string AoFocar() => null;

        /// <summary>O jogador entrou na lista com Enter.</summary>
        public virtual string AoEntrar(int agora) => null;

        /// <summary>O jogo avisou que o foco foi pra uma linha da lista.</summary>
        public virtual string AoIrPraLinha(int item, int agora) => null;

        /// <summary>O jogador, dentro da lista, apertou cima (-1) ou baixo (1).</summary>
        public virtual string Andar(int direcao) => null;

        /// <summary>Chamado a cada tick com o jogador dentro da lista.</summary>
        public virtual string Atualizar(int agora) => null;
    }
}

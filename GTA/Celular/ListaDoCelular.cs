namespace GtaAcessivel
{
    /// <summary>
    /// As linhas de uma tela do celular. O jogo só diz o número da linha focada;
    /// quem sabe o que está nela é a memória do script do celular.
    /// </summary>
    internal abstract class ListaDoCelular
    {
        /// <summary>Se a memória tem a cara esperada nesta versão do jogo.</summary>
        public abstract bool DaPraLer { get; }

        protected const string TextoSemLeitura = "O texto desta mensagem eu não consigo ler.";

        /// <summary>O texto da linha, ou null se o mod não sabe.</summary>
        public abstract string Linha(int linha);

        /// <summary>O texto de uma tela aberta a partir da linha (um submenu), ou null se o mod não sabe.</summary>
        public virtual string LinhaDeDentro(int linhaDeFora, int linha) => null;

        /// <summary>O que falar inteiro quando o jogador abre a linha (uma mensagem), ou null se não tem.</summary>
        public virtual string Conteudo(int linha) => null;

        /// <summary>O mesmo, pra uma linha de um submenu.</summary>
        public virtual string ConteudoDeDentro(int linhaDeFora, int linha) => null;

        /// <summary>Se abrir a linha não muda o estado do celular, e o leitor só percebe pela tecla.</summary>
        public virtual bool AbreSemMudarDeEstado => false;

        /// <summary>O jogador entrou numa linha agora.</summary>
        public virtual void AoAbrirLinha() { }

        /// <summary>
        /// O jogador escolheu uma linha de um submenu. Se ela abre outro submenu no
        /// lugar, devolve o título dele. Null se não abre.
        /// </summary>
        public virtual string TrocarMenuDeDentro(int linha) => null;
    }
}

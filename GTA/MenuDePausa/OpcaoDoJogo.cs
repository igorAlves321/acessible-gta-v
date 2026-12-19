using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Uma opção que o jogo grava no perfil do jogador: o número dela lá e como
    /// dizer o valor. Nela o mod segue os toques, porque a ordem é conhecida.
    /// </summary>
    internal sealed class OpcaoDoJogo : OpcaoDoMenu
    {
        private readonly int _perfil;
        private readonly string[] _valores;   // null numa barra
        private readonly int _maximo;         // na unidade do jogo
        private readonly int _passo;
        private readonly bool _invertida;

        private OpcaoDoJogo(string nome, int perfil, string[] valores, int maximo, int passo, bool invertida)
            : base(nome)
        {
            _perfil = perfil;
            _valores = valores;
            _maximo = maximo;
            _passo = passo;
            _invertida = invertida;
        }

        public override bool EhBarra => _valores == null;

        private int Posicoes => _maximo / _passo;

        public static OpcaoDoJogo Chave(string nome, int perfil) => Lista(nome, perfil, "desligado", "ligado");

        /// <param name="valores">Na ordem em que o jogo numera, a partir do zero.</param>
        public static OpcaoDoJogo Lista(string nome, int perfil, params string[] valores) =>
            new OpcaoDoJogo(nome, perfil, valores, valores.Length - 1, 1, false);

        /// <param name="invertida">O jogo grava quanto falta pro fim da barra, e não quanto tem.</param>
        public static OpcaoDoJogo Barra(string nome, int perfil, int maximo, int passo = 1, bool invertida = false) =>
            new OpcaoDoJogo(nome, perfil, null, maximo, passo, invertida);

        /// <summary>A posição gravada, contando do zero, ou null se não dá pra saber.</summary>
        public int? PosicaoGravada()
        {
            int posicao = Game.GetProfileSetting(_perfil) / _passo;
            if (posicao < 0 || posicao > Posicoes)
                return null;

            return _invertida ? Posicoes - posicao : posicao;
        }

        /// <summary>A posição depois de um toque pra um lado. Lista dá a volta; barra para no fim.</summary>
        public int Andar(int posicao, int direcao) => _valores != null
            ? Numeros.AndarEmCirculo(posicao, direcao, _valores.Length)
            : Numeros.Limitar(posicao + direcao, 0, Posicoes);

        public string TextoDe(int posicao) =>
            _valores != null ? Texto.De(_valores[posicao]) : Texto.De("{0} de {1}", posicao, Posicoes);

        public override string TextoGravado()
        {
            int? posicao = PosicaoGravada();
            return posicao == null ? null : TextoDe(posicao.Value);
        }
    }
}

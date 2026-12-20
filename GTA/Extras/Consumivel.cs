namespace GtaAcessivel
{
    /// <summary>Os grupos do cardápio, na ordem em que aparecem no menu.</summary>
    public enum TipoDeConsumo { Comida, BebidaSemAlcool, BebidaAlcoolica, Fumo }

    /// <summary>Uma coisa do cardápio e o que ela faz no personagem. Use as fábricas, uma por tipo.</summary>
    public sealed class Consumivel
    {
        private const int MsPorSegundo = 1000;

        private Consumivel(string nome, TipoDeConsumo tipo, int vida, int alcoolSegundos, int cannabisSegundos = 0)
        {
            Nome = nome;
            Tipo = tipo;
            Vida = vida;
            AlcoolMs = alcoolSegundos * MsPorSegundo;
            CannabisMs = cannabisSegundos * MsPorSegundo;
        }

        /// <summary>Em português. É traduzido na hora de falar.</summary>
        public string Nome { get; }

        public TipoDeConsumo Tipo { get; }

        /// <summary>Quanto de vida devolve, na escala do jogo (a barra cheia vale 100).</summary>
        public int Vida { get; }

        /// <summary>Quanto tempo de efeito soma no medidor de álcool.</summary>
        public int AlcoolMs { get; }

        /// <summary>Quanto tempo de efeito soma no medidor de cannabis.</summary>
        public int CannabisMs { get; }

        /// <summary>Não faz nada no personagem: só a fala, e a animação quando houver.</summary>
        public bool SemEfeito => Vida == 0 && AlcoolMs == 0 && CannabisMs == 0;

        public static Consumivel Comida(string nome, int vida) =>
            new Consumivel(nome, TipoDeConsumo.Comida, vida, 0);

        public static Consumivel SemAlcool(string nome, int vida) =>
            new Consumivel(nome, TipoDeConsumo.BebidaSemAlcool, vida, 0);

        public static Consumivel ComAlcool(string nome, int segundosDeEfeito) =>
            new Consumivel(nome, TipoDeConsumo.BebidaAlcoolica, 0, segundosDeEfeito);

        /// <summary>Tabaco: o jogo não tem efeito pra ele.</summary>
        public static Consumivel Tabaco(string nome) =>
            new Consumivel(nome, TipoDeConsumo.Fumo, 0, 0);

        public static Consumivel Cannabis(string nome, int segundosDeEfeito) =>
            new Consumivel(nome, TipoDeConsumo.Fumo, 0, 0, segundosDeEfeito);
    }
}

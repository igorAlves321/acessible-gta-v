namespace GtaAcessivel
{
    /// <summary>Um degrau do tumulto: quando começa e quantas brigas cabem nele.</summary>
    public sealed class FaseDoTumulto
    {
        /// <summary>Da mais calma pra mais violenta.</summary>
        public static readonly FaseDoTumulto[] Todas =
        {
            new FaseDoTumulto("bate-boca", 0, 0),
            new FaseDoTumulto("primeiras brigas", 30000, 2),
            new FaseDoTumulto("pancadaria", 120000, 5),
            new FaseDoTumulto("tumulto geral", 300000, 8),
        };

        private readonly string _nome;

        private FaseDoTumulto(string nome, int comecaEmMs, int maximoDeBrigas)
        {
            _nome = nome;
            ComecaEmMs = comecaEmMs;
            MaximoDeBrigas = maximoDeBrigas;
        }

        public string Nome => Texto.De(_nome);

        /// <summary>Tempo desde o começo do tumulto.</summary>
        public int ComecaEmMs { get; }

        /// <summary>Brigas ao mesmo tempo, com duas pessoas cada.</summary>
        public int MaximoDeBrigas { get; }

        /// <summary>Em que fase o tumulto está depois de tanto tempo.</summary>
        public static int IndiceEm(int decorridoMs)
        {
            int indice = 0;
            while (indice + 1 < Todas.Length && decorridoMs >= Todas[indice + 1].ComecaEmMs)
                indice++;
            return indice;
        }
    }
}

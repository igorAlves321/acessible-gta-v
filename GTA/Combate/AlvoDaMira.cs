namespace GtaAcessivel
{
    /// <summary>No que a mira presa segura. Muda pela tecla ou pelo menu "Combate".</summary>
    public enum AlvoDaMira
    {
        /// <summary>Inimigos de corpo inteiro, a pé ou no veículo. É o de sempre.</summary>
        Pessoas,

        /// <summary>Veículos com inimigo dentro ou marcados de vermelho, como o helicóptero da polícia.</summary>
        Veiculos,
    }

    public static class AlvosDaMira
    {
        /// <summary>"pessoas", "veículos": completa "Mira presa em ...".</summary>
        public static string Nome(AlvoDaMira alvo)
        {
            switch (alvo)
            {
                case AlvoDaMira.Veiculos: return Texto.De("veículos");
                default: return Texto.De("pessoas");
            }
        }
    }
}

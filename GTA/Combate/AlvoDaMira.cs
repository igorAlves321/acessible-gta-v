namespace GtaAcessivel
{
    /// <summary>No que a mira presa segura. Muda pela tecla ou pelo menu "Combate".</summary>
    public enum AlvoDaMira
    {
        /// <summary>Inimigos de corpo inteiro, a pé ou no veículo. É o de sempre.</summary>
        Pessoas,

        /// <summary>Veículos com inimigo dentro ou marcados de vermelho, como o helicóptero da polícia.</summary>
        Veiculos,

        /// <summary>Objetos marcados pela missão, vitrines e pontos marcados de vermelho no chão.</summary>
        Objetos,
    }

    public static class AlvosDaMira
    {
        /// <summary>"pessoas", "veículos", "objetos": completa "Mira presa em ...".</summary>
        public static string Nome(AlvoDaMira alvo)
        {
            switch (alvo)
            {
                case AlvoDaMira.Veiculos: return Texto.De("veículos");
                case AlvoDaMira.Objetos: return Texto.De("objetos");
                default: return Texto.De("pessoas");
            }
        }
    }
}

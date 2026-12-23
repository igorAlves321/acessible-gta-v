namespace GtaAcessivel
{
    /// <summary>
    /// O que o piloto está tentando fazer agora. Quem escolhe é o DecisorDoPiloto;
    /// quem faz é um JeitoDeIr do mesmo modo. Modo novo é uma linha aqui, uma regra
    /// no decisor e um jeito que faça.
    /// </summary>
    internal enum ModoDoPiloto
    {
        /// <summary>Não há o que fazer: o plano B para com segurança e devolve o controle.</summary>
        SemObjetivo,

        /// <summary>Ir até o destino do mapa (waypoint ou marcador seguido).</summary>
        IrAoDestino,

        /// <summary>Ir atrás de um alvo marcado que anda, a pé ou de carro.</summary>
        Perseguir,

        /// <summary>A polícia está vendo o jogador: se afastar dela.</summary>
        FugirDaPolicia,

        /// <summary>As estrelas piscam, a polícia perdeu de vista: se afastar com calma até elas sumirem.</summary>
        SeEsconder,
    }

    internal static class NomeDoModo
    {
        /// <summary>Nome curto pro diário, em português, que é a língua do diário.</summary>
        public static string NoDiario(ModoDoPiloto modo)
        {
            switch (modo)
            {
                case ModoDoPiloto.IrAoDestino: return "ir ao destino";
                case ModoDoPiloto.Perseguir: return "perseguir";
                case ModoDoPiloto.FugirDaPolicia: return "fugir da polícia";
                case ModoDoPiloto.SeEsconder: return "se esconder da polícia";
                default: return "sem objetivo";
            }
        }

        /// <summary>Fugir e se esconder são o mesmo jeito de ir: muda só a calma.</summary>
        public static ModoDoPiloto JeitoQueFaz(ModoDoPiloto modo) =>
            modo == ModoDoPiloto.SeEsconder ? ModoDoPiloto.FugirDaPolicia : modo;
    }
}

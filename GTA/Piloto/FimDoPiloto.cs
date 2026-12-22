namespace GtaAcessivel
{
    /// <summary>O jeito de ir terminou: o que falar ao devolver o controle.</summary>
    internal sealed class FimDoPiloto
    {
        public FimDoPiloto(string aviso, PrioridadeDaFala prioridade = PrioridadeDaFala.Critica)
        {
            Aviso = aviso;
            Prioridade = prioridade;
        }

        public string Aviso { get; }

        public PrioridadeDaFala Prioridade { get; }

        /// <summary>O veículo não passa daqui, mas a pé dá pra chegar no ponto.</summary>
        public bool FaltaIrAPe { get; set; }

        /// <summary>O que falar no lugar do aviso quando o mod vai descer e continuar a pé.</summary>
        public string AvisoIndoAPe { get; set; }
    }
}

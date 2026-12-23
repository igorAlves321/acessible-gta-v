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

        /// <summary>Dá pra ir a pé, mas é longe: se der pra soltar o carro preso, é melhor.</summary>
        public bool LongePraIrAPe { get; set; }

        /// <summary>O carro ficou preso e nenhuma ré tirou ele dali.</summary>
        public bool CarroPreso { get; set; }

        /// <summary>O que falar no lugar do aviso quando o mod vai descer e continuar a pé.</summary>
        public string AvisoIndoAPe { get; set; }
    }
}

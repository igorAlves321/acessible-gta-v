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
    }
}

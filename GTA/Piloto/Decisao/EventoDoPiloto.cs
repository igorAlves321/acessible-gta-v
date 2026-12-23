namespace GtaAcessivel
{
    internal enum TipoDeEvento
    {
        GanhouEstrelas,
        PerdeuEstrelas,
        EstrelasZeraram,
        EstrelasComecaramAPiscar,
        EstrelasPararamDePiscar,
        MissaoComecou,
        MissaoAcabou,
        ObjetivoMudou,
        DestinoSurgiu,
        DestinoSumiu,
        DestinoMudou,
        InimigosApareceram,
        InimigosSumiram,
        AlvoSurgiu,
        AlvoSumiu,
        AlvoSumiuDaVista,
        AlvoVoltouAVista,
        AlvoMudouDeVeiculo,
    }

    /// <summary>Algo que mudou no jogo entre duas leituras. O texto é só pro diário.</summary>
    internal sealed class EventoDoPiloto
    {
        public EventoDoPiloto(TipoDeEvento tipo, string texto)
        {
            Tipo = tipo;
            Texto = texto;
        }

        public TipoDeEvento Tipo { get; }

        public string Texto { get; }
    }
}

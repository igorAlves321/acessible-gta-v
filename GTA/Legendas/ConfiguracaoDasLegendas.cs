namespace GtaAcessivel
{
    /// <summary>Leitura das legendas do jogo, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDasLegendas
    {
        /// <summary>Fala as legendas do jogo assim que aparecem: diálogos, cenas e ligações.</summary>
        public bool Ler { get; set; } = true;

        /// <summary>Fala também os objetivos da missão, que saem no mesmo lugar da tela.</summary>
        public bool LerObjetivos { get; set; } = true;

        /// <summary>Nas cenas, diz quem aparece, onde e a hora, e o lugar novo quando a câmera corta.</summary>
        public bool DescreverCenas { get; set; } = true;
    }
}

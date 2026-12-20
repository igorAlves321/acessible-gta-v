namespace GtaAcessivel
{
    /// <summary>Achar coisas pela vista, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDaVista
    {
        /// <summary>
        /// Nas câmeras de olhar (a do celular, a luneta e a câmera de uma missão),
        /// diz onde está o alvo marcado pelo jogo e avisa quando ele entra no centro.
        /// </summary>
        public bool GuiarAteOAlvo { get; set; } = true;

        /// <summary>Junto do guia, tons que mostram pra que lado e altura mexer a câmera. Desligado, só a fala.</summary>
        public bool TonsDeGuia { get; set; } = true;

        /// <summary>Volume dos tons de guia, de 0 a 1.</summary>
        public float VolumeDosTons { get; set; } = 0.35f;
    }
}

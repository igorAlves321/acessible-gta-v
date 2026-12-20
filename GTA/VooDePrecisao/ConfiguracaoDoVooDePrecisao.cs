namespace GtaAcessivel
{
    /// <summary>Ajustes do voo de precisão, dentro de Voos no gtaAcessivel.json.</summary>
    public class ConfiguracaoDoVooDePrecisao
    {
        /// <summary>Toca o tom de altura e o bipe do alvo voando ou caindo de paraquedas.</summary>
        public bool TonsDeVoo { get; set; } = false;

        /// <summary>Volume dos tons de voo, de 0 a 1.</summary>
        public float VolumeDosTons { get; set; } = 0.3f;

        /// <summary>Metros acima do chão, ou do alvo, em que o helicóptero fica parado no ar.</summary>
        public int AlturaDoPairar { get; set; } = 10;

        /// <summary>Caindo com paraquedas fechado, avisa a hora de abrir.</summary>
        public bool AvisarPraAbrirOParaquedas { get; set; } = true;

        /// <summary>Metros acima do chão em que o aviso sai e o pouso guiado abre o paraquedas.</summary>
        public int AlturaPraAbrirOParaquedas { get; set; } = 200;
    }
}

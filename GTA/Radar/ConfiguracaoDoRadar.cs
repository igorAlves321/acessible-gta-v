namespace GtaAcessivel
{
    /// <summary>Ajustes do radar, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDoRadar
    {
        public bool Ligado { get; set; } = true;

        /// <summary>
        /// Quanto o radar bipa: 1 = só quando está quase encostando,
        /// 2 = a coisa mais perto, 3 = todas as zonas (as outras na metade do ritmo).
        /// </summary>
        public int Detalhe { get; set; } = 2;

        /// <summary>
        /// Só bipa o que está no caminho: à frente, na largura do corpo ou do carro
        /// (e atrás, andando de ré). Desligado, bipa também os lados.
        /// </summary>
        public bool SoNaFrente { get; set; } = true;

        /// <summary>
        /// A pé, bipa também parede, poste e mureta. Desligado, só pessoas e veículos: dentro
        /// de um prédio, o bipe das paredes toca o tempo todo e esconde o do objetivo.
        /// </summary>
        public bool BiparParedesAPe { get; set; }

        /// <summary>Até onde o radar olha a pé, em metros (correndo, 25% a mais).</summary>
        public float AlcanceAPe { get; set; } = 8f;

        /// <summary>Volume dos bipes, de 0 a 1.</summary>
        public float Volume { get; set; } = 0.5f;

        // Nota de cada tipo de coisa, em Hz.
        public float NotaPessoa { get; set; } = 440f;
        public float NotaCarroAndando { get; set; } = 620f;
        public float NotaCarroParado { get; set; } = 480f;
        public float NotaParede { get; set; } = 330f;
        public float NotaObstaculoBaixo { get; set; } = 1320f;
    }
}

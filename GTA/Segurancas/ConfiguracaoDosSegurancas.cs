namespace GtaAcessivel
{
    /// <summary>Ajustes dos seguranças, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDosSegurancas
    {
        // O grupo do jogador no jogo tem 7 lugares, e uma missão pode precisar de um.
        private const int LimiteMaximo = 6;
        private const int VelocidadeMinimaKmh = 20;
        private const int VelocidadeMaximaKmh = 150;

        /// <summary>Quantos seguranças dá pra ter ao mesmo tempo, de 1 a 6. Três cabem num carro comum com você.</summary>
        public int Limite { get; set; } = 3;

        /// <summary>Os seguranças lutam. Desligado, eles só acompanham.</summary>
        public bool Defender { get; set; } = true;

        /// <summary>Fala quando um segurança fica pra trás e quando alcança você. Morte é sempre falada.</summary>
        public bool AvisarDistancia { get; set; } = true;

        /// <summary>Repõe sozinho quem morre e traz pra perto quem fica pra trás.</summary>
        public bool VoltarSozinhos { get; set; } = false;

        /// <summary>
        /// Os seguranças ficam quando uma missão começa. Eles ocupam lugares no carro
        /// e no grupo que a missão pode precisar, por isso vem desligado.
        /// </summary>
        public bool FicarEmMissoes { get; set; } = false;

        /// <summary>Velocidade do mordomo levando você até o waypoint, em km/h, de 20 a 150.</summary>
        public int VelocidadeDoMordomoKmh { get; set; } = 60;

        internal int LimiteValido => Numeros.Limitar(Limite, 1, LimiteMaximo);

        internal float VelocidadeDoMordomoMs =>
            Numeros.Limitar(VelocidadeDoMordomoKmh, VelocidadeMinimaKmh, VelocidadeMaximaKmh) / 3.6f;
    }
}

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace GtaAcessivel
{
    /// <summary>A roupa dos seguranças. Nenhum é policial nem soldado, que reagem ao nível de procurado.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum ModeloDosSegurancas
    {
        Terno,
        LeaoDeChacara,
        Vigilante,
        Executivo,
    }

    /// <summary>A arma principal dos seguranças.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum ArmaDosSegurancas
    {
        Pistola,
        Submetralhadora,
        Fuzil,
        Escopeta,
    }

    /// <summary>Como os seguranças se arrumam em volta do jogador quando seguem a pé.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum FormacaoDosSegurancas
    {
        /// <summary>A do próprio jogo: cada um onde der.</summary>
        Solta,
        Circulo,
        Linha,
    }

    /// <summary>Como os seguranças lutam: o quanto avançam e a que distância do inimigo.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum EstiloDeCombate
    {
        /// <summary>Avançam quando dá e usam cobertura, a meia distância.</summary>
        Equilibrado,
        Agressivo,
        Defensivo,
        DeLonge,

        /// <summary>Lutam sem sair de perto do jogador.</summary>
        ColadoEmMim,
    }

    /// <summary>Ajustes dos seguranças, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDosSegurancas
    {
        // O grupo do jogador no jogo tem 7 lugares além dele. Uma missão que põe
        // alguém no grupo (como o Lamar) quebra com ele lotado: ficando em missões, sobra um.
        private const int LimiteMaximo = 7;
        private const int LimiteEmMissoes = 6;
        private const int VelocidadeMinimaKmh = 20;
        private const int VelocidadeMaximaKmh = 150;
        private const int ColeteMaximo = 100;

        /// <summary>
        /// Quantos seguranças dá pra ter ao mesmo tempo, de 1 a 7 (até 6 com FicarEmMissoes).
        /// Três cabem num carro comum com você.
        /// </summary>
        public int Limite { get; set; } = 3;

        /// <summary>A roupa de quem for chamado daqui pra frente.</summary>
        public ModeloDosSegurancas Modelo { get; set; } = ModeloDosSegurancas.Terno;

        /// <summary>A arma principal. Todos levam também uma submetralhadora pra atirar de dentro do carro.</summary>
        public ArmaDosSegurancas Arma { get; set; } = ArmaDosSegurancas.Fuzil;

        public FormacaoDosSegurancas Formacao { get; set; } = FormacaoDosSegurancas.Solta;

        /// <summary>Colete ao chegar e ao curar, de 0 a 100.</summary>
        public int Colete { get; set; } = 100;

        /// <summary>Os seguranças lutam. Desligado, eles só acompanham.</summary>
        public bool Defender { get; set; } = true;

        /// <summary>Como eles lutam. Vale pra quem já está na equipe e pra quem chegar.</summary>
        public EstiloDeCombate Estilo { get; set; } = EstiloDeCombate.Equilibrado;

        /// <summary>Nada fere os seguranças. Desligado, eles podem morrer como qualquer um.</summary>
        public bool Invenciveis { get; set; } = false;

        /// <summary>Fala quando um segurança fica pra trás e quando alcança você. Morte é sempre falada.</summary>
        public bool AvisarDistancia { get; set; } = true;

        /// <summary>Fala quando a vida de um segurança cai pra três quartos, metade e um quarto. Uma vez por faixa, até ele ser curado.</summary>
        public bool AvisarVida { get; set; } = true;

        /// <summary>Repõe sozinho quem morre e traz pra perto quem fica pra trás.</summary>
        public bool VoltarSozinhos { get; set; } = false;

        /// <summary>
        /// Os seguranças ficam quando uma missão começa. Eles ocupam lugares no carro
        /// e no grupo que a missão pode precisar, por isso vem desligado.
        /// </summary>
        public bool FicarEmMissoes { get; set; } = false;

        /// <summary>Avisa quem está com arma de fogo na mão por perto, antes de atirar. Vale mesmo sem seguranças.</summary>
        public bool AvisarArmados { get; set; } = true;

        /// <summary>Bipa do lado em que o mordomo está, pra achar ele. Fica quieto com você no mesmo veículo que ele.</summary>
        public bool BipeDoMordomo { get; set; } = false;

        /// <summary>Velocidade do mordomo levando você até o waypoint, em km/h, de 20 a 150.</summary>
        public int VelocidadeDoMordomoKmh { get; set; } = 60;

        internal int LimiteValido => Numeros.Limitar(Limite, 1, LimiteMaximoAgora);

        /// <summary>7, ou 6 se os seguranças ficam em missões.</summary>
        internal int LimiteMaximoAgora => FicarEmMissoes ? LimiteEmMissoes : LimiteMaximo;

        internal int ColeteValido => Numeros.Limitar(Colete, 0, ColeteMaximo);

        internal float VelocidadeDoMordomoMs =>
            Numeros.Limitar(VelocidadeDoMordomoKmh, VelocidadeMinimaKmh, VelocidadeMaximaKmh) / TextoDeVelocidade.KmhPorMetroPorSegundo;
    }
}

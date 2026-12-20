namespace GtaAcessivel
{
    /// <summary>Avisos sobre onde você está e pra onde vai, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDosAvisosDoMundo
    {
        /// <summary>Fala o nome da rua quando você entra numa rua nova, a pé ou no veículo.</summary>
        public bool AvisarRuaNova { get; set; } = true;

        /// <summary>Fala o nome do bairro quando você entra num bairro novo.</summary>
        public bool AvisarBairroNovo { get; set; } = true;

        /// <summary>Fala o ponto cardeal (8 direções) quando você vira pra outro lado.</summary>
        public bool AvisarRumoNovo { get; set; } = false;

        /// <summary>Avisa quando o aeroporto, Fort Zancudo ou a penitenciária aparecem perto, e quando você entra ou sai deles.</summary>
        public bool AvisarAreaRestrita { get; set; } = true;

        /// <summary>Fala quando o nível de procurado muda ("Procurado: 2 estrelas") e quando você despista a polícia.</summary>
        public bool AvisarProcurado { get; set; } = true;
    }
}

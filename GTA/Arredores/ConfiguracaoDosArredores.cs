namespace GtaAcessivel
{
    /// <summary>Avisos de perigos e coisas úteis a pé, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDosArredores
    {
        /// <summary>Avisa queda e barranco à frente.</summary>
        public bool AvisarQueda { get; set; } = true;

        /// <summary>Queda menor que isso, em metros, não é avisada. Nunca vale menos que 1,2 (escada dispararia).</summary>
        public float QuedaMinima { get; set; } = 1.5f;

        /// <summary>Avisa água funda à frente.</summary>
        public bool AvisarAgua { get; set; } = true;

        /// <summary>Avisa veículo vindo rápido na sua direção.</summary>
        public bool AvisarVeiculoVindo { get; set; } = true;

        /// <summary>Dirigindo, avisa veículo vindo rápido de lado ou de trás pra bater no seu.</summary>
        public bool AvisarTransito { get; set; } = true;

        /// <summary>Fala quando você entra ou sai de lugar fechado.</summary>
        public bool AvisarLugarFechado { get; set; } = true;

        /// <summary>Fala quando você se prende ou se solta de uma escada de mão.</summary>
        public bool AvisarEscadaDeMao { get; set; } = true;

        /// <summary>Fala as portas que aparecem perto, sem precisar do NumPad 5.</summary>
        public bool AvisarPortas { get; set; } = false;

        /// <summary>Fala os itens de pegar que aparecem perto.</summary>
        public bool AvisarItens { get; set; } = false;

        /// <summary>Bipe que guia até o item de pegar mais perto, até 20 metros, e diz o item a 2 metros.</summary>
        public bool GuiarAteItem { get; set; } = false;

        /// <summary>Fala casa, hospital, loja de armas e outros lugares do mapa quando você passa perto.</summary>
        public bool AvisarLugaresUteis { get; set; } = true;

        /// <summary>Fala quando o chão começa a subir ou a descer, e quando volta a ficar plano.</summary>
        public bool AvisarLadeira { get; set; } = true;

        /// <summary>Debaixo d'água, fala a profundidade a cada 2 metros e avisa a volta à superfície.</summary>
        public bool AvisarProfundidade { get; set; } = true;

        /// <summary>No veículo, fala quando lataria, motor ou tanque cai abaixo de 75%, 50%, 25% e 10%.</summary>
        public bool AvisarDanoDoVeiculo { get; set; } = true;

        /// <summary>Procurado, fala quantos policiais e helicópteros da polícia estão por perto quando o número muda.</summary>
        public bool AvisarPolicia { get; set; } = true;

        /// <summary>Volume dos tons destes avisos, de 0 a 1. Zero deixa só a fala.</summary>
        public float VolumeDosTons { get; set; } = 0.5f;

        /// <summary>Anota no log o fôlego que o jogo informa, pra descobrir a unidade. Não fala nada.</summary>
        public bool AnotarFolegoNoLog { get; set; } = true;
    }
}

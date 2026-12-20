namespace GtaAcessivel
{
    /// <summary>Ajustes dos voos, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDosVoos
    {
        private ConfiguracaoDoVooDePrecisao _precisao = new ConfiguracaoDoVooDePrecisao();

        /// <summary>True: o jogador vai no banco do piloto e o mod dá as tarefas a ele. False: um piloto do jogo leva.</summary>
        public bool JogadorPilota { get; set; } = false;

        /// <summary>Tons de altura e do alvo, pairar, gancho e paraquedas. Arquivo antigo sem a seção fica com o padrão.</summary>
        public ConfiguracaoDoVooDePrecisao Precisao
        {
            get => _precisao;
            set => _precisao = value ?? new ConfiguracaoDoVooDePrecisao();
        }
    }
}

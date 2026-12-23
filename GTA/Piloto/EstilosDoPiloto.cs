using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O jeito de dirigir do piloto de carro, nas bandeiras da tarefa de dirigir do jogo. É um
    /// só, sem escolha: quem decide a hora de correr e de frear é o RitmoDoPiloto, pela rua.
    /// </summary>
    internal static class EstilosDoPiloto
    {
        /// <summary>
        /// Como quem joga: costura o trânsito, usa a contramão pra ultrapassar e não
        /// para no sinal, mas desvia de tudo o que está parado e freia se não couber.
        /// Não corta a esquina: por dentro dela ficam os postes, e gravando o piloto
        /// que cortava deu umas 6 batidas por minuto.
        /// </summary>
        public const VehicleDrivingFlags Viagem = VehicleDrivingFlags.DrivingModeAvoidVehicles
            | VehicleDrivingFlags.AllowGoingWrongWay
            | VehicleDrivingFlags.SteerAroundStationaryVehicles
            | VehicleDrivingFlags.SteerAroundObjects
            | VehicleDrivingFlags.SteerAroundPeds;

        /// <summary>Com a polícia atrás, também por beco, terra e estacionamento.</summary>
        public const VehicleDrivingFlags Fugindo = Viagem
            | VehicleDrivingFlags.UseShortCutLinks
            | VehicleDrivingFlags.UseSwitchedOffNodes;

        /// <summary>
        /// Pros últimos metros: esperando os outros, e por fora da rua se for preciso
        /// (beira da pista, garagem, estacionamento).
        /// </summary>
        public const VehicleDrivingFlags Manobrando = VehicleDrivingFlags.DrivingModeStopForVehicles
            | VehicleDrivingFlags.UseSwitchedOffNodes
            | VehicleDrivingFlags.PreferNavmeshRoute;

        /// <summary>
        /// Acelerador no fundo na direção guiada. Gravando um jogador na cidade, dois terços do
        /// tempo ficaram entre 80 e 120 km/h.
        /// </summary>
        public const int VelocidadeDaGuiadaKmh = 110;

        /// <summary>As escolhas de caminho do menu Piloto, somadas ao jeito de dirigir.</summary>
        public static VehicleDrivingFlags OpcoesDeCaminho(ConfiguracaoDaDirecao direcao)
        {
            VehicleDrivingFlags opcoes = 0;
            if (direcao.EvitarRodovias)
                opcoes |= VehicleDrivingFlags.TryToAvoidHighways;
            if (direcao.UsarEstradasDeTerra)
                opcoes |= VehicleDrivingFlags.UseSwitchedOffNodes;
            return opcoes;
        }
    }
}

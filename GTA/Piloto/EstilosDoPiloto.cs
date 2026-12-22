using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O que cada estilo do piloto de carro quer dizer pro jogo (as bandeiras da
    /// tarefa de dirigir) e pro jogador (nome e explicação). Estilo novo é um valor
    /// em EstiloDoPiloto, um caso em cada método daqui e uma linha em _jeitosDeIr.
    /// </summary>
    internal static class EstilosDoPiloto
    {
        /// <summary>Respeita sinal, para pra carros e pedestres e contorna o que está parado.</summary>
        private const VehicleDrivingFlags Calmo = VehicleDrivingFlags.DrivingModeStopForVehicles;

        /// <summary>Desvia de carro lento ou parado em vez de esperar, mas para no sinal e pra pedestre.</summary>
        private const VehicleDrivingFlags Agil = VehicleDrivingFlags.DrivingModeAvoidVehiclesStopForPedsObeyLights;

        /// <summary>Passa sinal fechado e ultrapassa, mas ainda desvia de carro e de gente.</summary>
        private const VehicleDrivingFlags Corrida = VehicleDrivingFlags.DrivingModeAvoidVehicles
            | VehicleDrivingFlags.SteerAroundStationaryVehicles
            | VehicleDrivingFlags.SteerAroundObjects
            | VehicleDrivingFlags.SteerAroundPeds;

        /// <summary>
        /// Como quem joga: costura o trânsito, usa a contramão pra ultrapassar e não
        /// para no sinal, mas desvia de tudo o que está parado e freia se não couber.
        /// Não corta a esquina: por dentro dela ficam os postes, e gravando o piloto
        /// que cortava deu umas 6 batidas por minuto.
        /// </summary>
        private const VehicleDrivingFlags Jogador = VehicleDrivingFlags.DrivingModeAvoidVehicles
            | VehicleDrivingFlags.AllowGoingWrongWay
            | VehicleDrivingFlags.SteerAroundStationaryVehicles
            | VehicleDrivingFlags.SteerAroundObjects
            | VehicleDrivingFlags.SteerAroundPeds;

        /// <summary>Com a polícia atrás, também por beco, terra e estacionamento. Não é um estilo do menu.</summary>
        public const VehicleDrivingFlags Fugindo = Jogador
            | VehicleDrivingFlags.UseShortCutLinks
            | VehicleDrivingFlags.UseSwitchedOffNodes;

        /// <summary>
        /// Pros últimos metros: esperando os outros, e por fora da rua se for preciso
        /// (beira da pista, garagem, estacionamento). Não é um estilo do menu.
        /// </summary>
        public const VehicleDrivingFlags Manobrando = VehicleDrivingFlags.DrivingModeStopForVehicles
            | VehicleDrivingFlags.UseSwitchedOffNodes
            | VehicleDrivingFlags.PreferNavmeshRoute;

        // Começa devagar quem para no sinal; a corrida começa perto da velocidade de rodovia.
        private const int InicialCalmoKmh = 50;
        private const int InicialAgilKmh = 70;

        // Gravando um jogador na cidade, dois terços do tempo ficaram entre 80 e 120 km/h,
        // e nos cruzamentos ele quase não tirou o pé (83 km/h de média).
        private const int InicialJogadorKmh = 110;
        private const int InicialNaCorridaKmh = 130;

        /// <summary>A ordem em que o menu passa pelos estilos.</summary>
        public static EstiloDoPiloto Seguinte(EstiloDoPiloto estilo)
        {
            switch (estilo)
            {
                case EstiloDoPiloto.Calmo: return EstiloDoPiloto.Agil;
                case EstiloDoPiloto.Agil: return EstiloDoPiloto.Jogador;
                case EstiloDoPiloto.Jogador: return EstiloDoPiloto.Corrida;
                default: return EstiloDoPiloto.Calmo;
            }
        }

        public static VehicleDrivingFlags Bandeiras(EstiloDoPiloto estilo)
        {
            switch (estilo)
            {
                case EstiloDoPiloto.Agil: return Agil;
                case EstiloDoPiloto.Jogador: return Jogador;
                case EstiloDoPiloto.Corrida: return Corrida;
                default: return Calmo;
            }
        }

        public static int VelocidadeInicialKmh(EstiloDoPiloto estilo)
        {
            switch (estilo)
            {
                case EstiloDoPiloto.Agil: return InicialAgilKmh;
                case EstiloDoPiloto.Jogador: return InicialJogadorKmh;
                case EstiloDoPiloto.Corrida: return InicialNaCorridaKmh;
                default: return InicialCalmoKmh;
            }
        }

        /// <summary>
        /// Se o motorista arranca e ultrapassa como quem está jogando.
        /// Quem usa volta ao normal com RotaDeCarro.PrepararMotorista ao terminar.
        /// </summary>
        public static bool DirigeComoJogador(EstiloDoPiloto estilo) => estilo == EstiloDoPiloto.Jogador;

        /// <summary>
        /// Se vai no limite do carro e o mod cuida do ritmo (freia antes da esquina e do
        /// trânsito). Os outros estilos param no sinal e andam na velocidade deles.
        /// </summary>
        public static bool VaiNoLimite(EstiloDoPiloto estilo) =>
            estilo == EstiloDoPiloto.Jogador || estilo == EstiloDoPiloto.Corrida;

        public static string Nome(EstiloDoPiloto estilo)
        {
            switch (estilo)
            {
                case EstiloDoPiloto.Agil: return Texto.De("ágil");
                case EstiloDoPiloto.Jogador: return Texto.De("jogador");
                case EstiloDoPiloto.Corrida: return Texto.De("corrida");
                default: return Texto.De("calmo");
            }
        }

        /// <summary>Uma frase do que muda na rua, pra quem acabou de escolher.</summary>
        public static string Explicacao(EstiloDoPiloto estilo)
        {
            switch (estilo)
            {
                case EstiloDoPiloto.Agil: return Texto.De("Desvia do trânsito, mas para no sinal e pra pedestre.");
                case EstiloDoPiloto.Jogador: return Texto.De("Dirige como quem joga: no limite do carro, freia antes das curvas, ultrapassa pela contramão e não espera sinal.");
                case EstiloDoPiloto.Corrida: return Texto.De("No limite do carro. Não espera sinal e ultrapassa.");
                default: return Texto.De("Respeita sinal e espera os outros carros.");
            }
        }

        /// <summary>As escolhas de caminho do menu Piloto, somadas ao estilo.</summary>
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

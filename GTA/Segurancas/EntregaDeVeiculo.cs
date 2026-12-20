using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>O mordomo traz um veículo até a rua mais perto do jogador, buzina e desce.</summary>
    internal sealed class EntregaDeVeiculo : ServicoDoMordomo
    {
        private const VehicleHash ModeloNovo = VehicleHash.Schafter2;

        private const float DistanciaMaximaDaRua = 80f;
        private const float JaEstaPerto = 15f;

        // Mais longe que isso as ruas do caminho podem nem estar carregadas: o veículo começa mais perto.
        private const float LongeDemaisPraDirigir = 150f;

        private const float DistanciaDeParada = 5f;
        private const float RaioDeChegada = 12f;
        private const int ParadoAteRefazerMs = 8000;
        private const int MaximoDeTentativas = 3;
        private const int LimiteDaEntregaMs = 180000;

        private const float VelocidadeNoCaminho = 13f; // m/s, uns 47 km/h
        private const float VelocidadePerto = 6f;
        private const float DistanciaDoAvisoDeChegada = 40f;
        private const int BuzinadaDeChegadaMs = 700;

        /// <summary>O jogador andou mais que isso: o mordomo vai pra rua mais perto do lugar novo.</summary>
        private const float JogadorMudouDeLugar = 25f;

        // Não espera sinal, mas para pra carros e pedestres.
        private readonly RotaDeCarro _rota = new RotaDeCarro(DistanciaDeParada, RaioDeChegada,
            ParadoAteRefazerMs, VehicleDrivingFlags.DrivingModeStopForVehiclesIgnoreLights);

        private readonly Tentativas _tentativas = new Tentativas(MaximoDeTentativas);
        private readonly VeiculoDoMordomo _guardado;
        private CargaDeModelo _carga;
        private Vector3 _jogadorEstava;
        private Vector3 _rua;
        private bool _avisouChegando;
        private int _saiuEm;

        public EntregaDeVeiculo(VeiculoDoMordomo guardado)
        {
            _guardado = guardado;
        }

        protected override string SituacaoDoTrabalho => _carga != null
            ? Texto.De("buscando um carro")
            : Texto.De("trazendo {0}", _guardado.Descrever());

        public void TrazerNovo(Seguranca mordomo) => Buscar(mordomo, ModeloNovo, Texto.De("O mordomo foi buscar um carro."));

        /// <summary>O modelo escolhido no menu Criar veículo.</summary>
        public void TrazerModelo(Seguranca mordomo, Model modelo, string nome)
        {
            if (MordomoSabeDirigir(Vehicle.GetModelClass(modelo)))
                Buscar(mordomo, modelo, Texto.De("O mordomo foi buscar {0}.", nome));
            else
                Fala.Pedir(Texto.De("O mordomo só traz carro, moto ou caminhão."));
        }

        private void Buscar(Seguranca mordomo, Model modelo, string fala)
        {
            string motivo = MotivoPraNaoTrazer();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            Comecar(mordomo, null);
            _carga = new CargaDeModelo(modelo);
            Fala.Pedir(fala);
        }

        public void TrazerUltimo(Seguranca mordomo)
        {
            Vehicle ultimo = Game.Player.LastVehicle;
            string motivo = MotivoPraNaoTrazer() ?? MotivoDoVeiculo(ultimo);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            Vector3 aqui = Game.Player.Character.Position;
            Vector3 partida = ultimo.Position;
            float rumo = ultimo.Heading;
            bool longe = Geometria.Distancia2D(aqui, partida) > LongeDemaisPraDirigir;
            if (longe && !PontoDePartida.Tentar(aqui, out partida, out rumo))
            {
                Fala.Pedir(Texto.De("Não achei rua livre pro mordomo chegar aqui."));
                return;
            }

            _guardado.Guardar(ultimo, false);
            if (longe)
            {
                ultimo.Position = partida;
                ultimo.Heading = rumo;
                ultimo.PlaceOnGround();
            }

            Comecar(mordomo, ultimo);
            Sair();
        }

        protected override void Continuar()
        {
            if (_carga != null)
                EsperarModelo();
            else if (!Veiculo.Exists() || Veiculo.IsDead)
                Terminar(Texto.De("O veículo do mordomo quebrou."), PrioridadeDaFala.Critica);
            else if (Game.Player.Character.IsInVehicle(Veiculo))
                Terminar(Texto.De("Você entrou no veículo. O mordomo vai descer."));
            else if (!AoVolante)
                Terminar(Texto.De("O mordomo perdeu o volante.") + " " + _guardado.Descrever() + ".", PrioridadeDaFala.Critica);
            else
                Dirigir();
        }

        protected override void AoLargar()
        {
            _carga?.Soltar();
            _carga = null;
        }

        /// <summary>De quebra, guarda a rua em que o jogador vai receber o veículo.</summary>
        private string MotivoPraNaoTrazer()
        {
            Ped eu = Game.Player.Character;
            if (eu.IsInVehicle())
                return Texto.De("Você já está num veículo. Desça primeiro.");
            if (Corpo.EmInterior(eu))
                return Texto.De("Vá pra rua pro mordomo trazer o veículo.");

            return AtualizarRua() ? null : Texto.De("Não tem rua perto de você. Vá pra perto de uma.");
        }

        private static string MotivoDoVeiculo(Vehicle veiculo)
        {
            if (veiculo == null || !veiculo.Exists())
                return Texto.De("Seu último veículo não existe mais. Peça um carro novo.");
            if (veiculo.IsDead)
                return Texto.De("Seu último veículo está destruído. Peça um carro novo.");
            if (!MordomoSabeDirigir(veiculo.ClassType))
                return Texto.De("O mordomo só traz carro, moto ou caminhão.");
            if (!veiculo.IsSeatFree(VehicleSeat.Driver) || veiculo.PassengerCount > 0)
                return Texto.De("Tem gente no seu último veículo.");
            // Veículo de script durante uma missão é da missão: levar ele embora pode quebrá-la.
            if (veiculo.IsPersistent && Game.IsMissionActive)
                return Texto.De("Seu último veículo é da missão. Peça um carro novo.");

            Ped eu = Game.Player.Character;
            return Geometria.Distancia2D(eu.Position, veiculo.Position) <= JaEstaPerto
                ? Texto.De("Seu último veículo já está perto: {0}.", TextoDePosicao.NoChaoAte(veiculo.Position))
                : null;
        }

        private static bool MordomoSabeDirigir(VehicleClass classe) =>
            Veiculos.EhDeRua(classe) && classe != VehicleClass.Cycles;

        /// <summary>False se não há rua perto do jogador. Nesse caso vale a última que serviu.</summary>
        private bool AtualizarRua()
        {
            Vector3 aqui = Game.Player.Character.Position;
            _jogadorEstava = aqui;
            if (!Terreno.TentarRua(aqui, true, out Vector3 rua, out _)
                || Geometria.Distancia2D(aqui, rua) > DistanciaMaximaDaRua)
                return false;

            _rua = rua;
            return true;
        }

        private void EsperarModelo()
        {
            if (_carga.Estado == EstadoDaCarga.Carregando)
                return;

            if (_carga.Estado == EstadoDaCarga.Falhou)
                Terminar(Texto.De("O jogo não carregou o carro do mordomo."), PrioridadeDaFala.Critica);
            else if (!PontoDePartida.Tentar(Game.Player.Character.Position, out Vector3 partida, out float rumo))
                Terminar(Texto.De("Não achei rua livre pro mordomo chegar aqui."), PrioridadeDaFala.Critica);
            else
                CriarCarro(partida, rumo);
        }

        private void CriarCarro(Vector3 partida, float rumo)
        {
            Vehicle novo = World.CreateVehicle(_carga.Modelo, partida, rumo);
            if (novo == null || !novo.Exists())
            {
                Terminar(Texto.De("O jogo não deixou criar o carro do mordomo."), PrioridadeDaFala.Critica);
                return;
            }

            _guardado.Guardar(novo, true);
            _carga.Soltar();
            _carga = null;
            novo.PlaceOnGround();
            Assumir(novo);
            Sair();
        }

        private void Sair()
        {
            Mordomo.EntrarEmServico();
            Mordomo.Pessoa.SetIntoVehicle(Veiculo, VehicleSeat.Driver);
            Veiculo.IsEngineRunning = true;

            _saiuEm = Game.GameTime;
            _avisouChegando = false;
            _tentativas.Reiniciar(Veiculo.Position);
            _rota.Preparar(Mordomo.Pessoa, Veiculo);
            AtualizarRua();
            _rota.IrPara(_rua, VelocidadeNoCaminho);
            Fala.Pedir(Texto.De("Mordomo a caminho com {0}.", _guardado.Descrever()));
        }

        private void Dirigir()
        {
            Ped eu = Game.Player.Character;
            if (Geometria.Distancia2D(eu.Position, _jogadorEstava) > JogadorMudouDeLugar && AtualizarRua())
                _rota.IrPara(_rua, _avisouChegando ? VelocidadePerto : VelocidadeNoCaminho);

            AvisarSeEstaChegando(eu);

            AndamentoDaRota andamento = _rota.Conferir();
            if (andamento == AndamentoDaRota.Chegou)
                Entregar(Texto.De("Mordomo chegou."));
            else if (andamento == AndamentoDaRota.Refeita && !_tentativas.PodeTentar(Veiculo.Position))
                Entregar(Texto.De("O mordomo não consegue chegar mais perto."));
            else if (Game.GameTime - _saiuEm > LimiteDaEntregaMs)
                Entregar(Texto.De("O mordomo demorou demais e parou."));
        }

        private void AvisarSeEstaChegando(Ped eu)
        {
            if (_avisouChegando || Geometria.Distancia2D(eu.Position, Veiculo.Position) > DistanciaDoAvisoDeChegada)
                return;

            _avisouChegando = true;
            _rota.MudarVelocidade(VelocidadePerto);
            Fala.Pedir(Texto.De("Mordomo chegando, {0}.", TextoDePosicao.NoChaoAte(Veiculo.Position)));
        }

        private void Entregar(string comeco)
        {
            Terminar(comeco + " " + _guardado.Descrever() + ".", PrioridadeDaFala.Critica);
            Veiculo.SoundHorn(BuzinadaDeChegadaMs);
        }
    }
}

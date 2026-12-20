using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    internal enum AndamentoDoCarro { Preparando, Pronto, Falhou }

    /// <summary>
    /// Depois do pouso, cria um carro do lado do avião e passa o jogador pro
    /// volante. O avião fica: quem pediu apaga ele no tick seguinte, com o jogador
    /// já fora dele. Um passo por tick: carregar o modelo e procurar a vaga, um
    /// lugar por vez.
    /// </summary>
    internal sealed class CarroNaPista
    {
        private static readonly Model ModeloDoCarro = VehicleHash.Tailgater;

        private CargaDeModelo _carga;
        private VagaPraVeiculo _vaga;
        private Vehicle _carro;

        /// <summary>O carro, depois de Pronto. Quem pediu passa a cuidar dele.</summary>
        public Vehicle Carro => _carro;

        /// <summary>O motivo da falha, pronto pra falar.</summary>
        public string Motivo { get; private set; }

        public void Comecar() => _carga = new CargaDeModelo(ModeloDoCarro);

        public AndamentoDoCarro Conferir(TripulacaoDoVoo tripulacao)
        {
            if (_vaga == null)
                return EsperarModelo();

            if (_vaga.Continuar(out Vector3 lugar))
                return Colocar(lugar, tripulacao);

            return _vaga.Acabou
                ? Falhar(Texto.De("Não achei lugar pro carro do lado do avião."))
                : AndamentoDoCarro.Preparando;
        }

        /// <summary>Interrompido antes de pronto: devolve o modelo e apaga o carro, se já existe.</summary>
        public void Largar()
        {
            _carga?.Soltar();
            _carga = null;
            Limpeza.Tentar("o carro do voo", () => Descarte.VeiculoCriado(_carro));
            _carro = null;
        }

        private AndamentoDoCarro EsperarModelo()
        {
            switch (_carga.Estado)
            {
                case EstadoDaCarga.Pronto:
                    _vaga = new VagaPraVeiculo(Game.Player.Character, _carga.Modelo);
                    return AndamentoDoCarro.Preparando;
                case EstadoDaCarga.Falhou:
                    return Falhar(Texto.De("O jogo não carregou o carro."));
                default:
                    return AndamentoDoCarro.Preparando;
            }
        }

        private AndamentoDoCarro Colocar(Vector3 lugar, TripulacaoDoVoo tripulacao)
        {
            float rumo = tripulacao.Existe ? tripulacao.Aeronave.Heading : Game.Player.Character.Heading;
            _carro = World.CreateVehicle(_carga.Modelo, lugar, rumo);
            _carga.Soltar();
            _carga = null;
            if (_carro == null || !_carro.Exists())
                return Falhar(Texto.De("O jogo não deixou criar o carro."));

            _carro.PlaceOnGround();
            _carro.PreviouslyOwnedByPlayer = true;
            _carro.NeedsToBeHotwired = false;
            Game.Player.Character.SetIntoVehicle(_carro, VehicleSeat.Driver);
            return AndamentoDoCarro.Pronto;
        }

        private AndamentoDoCarro Falhar(string motivo)
        {
            Motivo = motivo;
            Largar();
            return AndamentoDoCarro.Falhou;
        }
    }
}

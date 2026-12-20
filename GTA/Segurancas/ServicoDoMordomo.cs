using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Um trabalho do mordomo ao volante. Aqui fica o que é igual em todos: um por
    /// vez, perceber que o mordomo morreu, parar o carro, descer e voltar a seguir.
    /// </summary>
    internal abstract class ServicoDoMordomo
    {
        private const int IntervaloMs = 500;
        private const int LimiteParaDescerMs = 10000;
        private const float VelocidadeDeParado = 1f; // m/s
        private const float DistanciaDaFreada = 8f;
        private const int SeguraParadoPorS = 1;

        private readonly Intervalo _checagem = new Intervalo(IntervaloMs);
        private bool _descendo;
        private bool _mandouDescer;
        private int _descendoDesde;

        public bool EmAndamento { get; private set; }

        protected Seguranca Mordomo { get; private set; }

        /// <summary>Null enquanto o veículo ainda não existe.</summary>
        protected Vehicle Veiculo { get; private set; }

        /// <summary>O que ele está fazendo, pra consulta ("trazendo Sentinel, 60 metros, à direita").</summary>
        public string Situacao => _descendo ? Texto.De("descendo do veículo") : SituacaoDoTrabalho;

        protected abstract string SituacaoDoTrabalho { get; }

        protected bool AoVolante => Veiculo != null && Veiculo.Exists() && Veiculo.Driver == Mordomo.Pessoa;

        public void Tick()
        {
            if (!EmAndamento)
                return;

            if (!Mordomo.Vivo)
            {
                // A morte dele quem fala é a central.
                Largar();
                AoPerderMordomo();
            }
            else if (_checagem.Passou(Game.GameTime))
            {
                if (_descendo)
                    Descer();
                else
                    Continuar();
            }
        }

        /// <summary>O jogador mandou parar. Quem voa pousa antes.</summary>
        public virtual void Parar() => Terminar(Texto.De("O mordomo parou o serviço."));

        /// <summary>Larga tudo na hora, sem falar: o mordomo morreu, foi embora ou deu erro.</summary>
        public void Largar()
        {
            if (!EmAndamento)
                return;

            EmAndamento = false;
            _descendo = false;
            AoLargar();
            PararVeiculo();
        }

        protected void Comecar(Seguranca mordomo, Vehicle veiculo)
        {
            Mordomo = mordomo;
            Veiculo = veiculo;
            _descendo = false;
            EmAndamento = true;
        }

        protected void Assumir(Vehicle veiculo) => Veiculo = veiculo;

        protected abstract void Continuar();

        /// <summary>Solta o que o serviço segurava além do veículo.</summary>
        protected virtual void AoLargar()
        {
        }

        protected virtual void AoPerderMordomo()
        {
        }

        /// <summary>O mordomo já desceu e o banco do motorista pode estar livre.</summary>
        protected virtual void AoDescer()
        {
        }

        /// <summary>Fala o resultado e manda o mordomo parar, descer e voltar a seguir.</summary>
        protected void Terminar(string aviso, PrioridadeDaFala prioridade = PrioridadeDaFala.Informativa)
        {
            Fala.Pedir(aviso, prioridade);
            if (_descendo)
                return;

            _descendo = true;
            _mandouDescer = false;
            _descendoDesde = Game.GameTime;
            AoLargar();
            PararVeiculo();
        }

        /// <summary>Com o mordomo fora, passa o jogador, se ainda estiver no veículo, pro volante.</summary>
        protected static void PassarOVolante(Ped jogador, Vehicle veiculo)
        {
            if (!jogador.Exists() || jogador.IsDead || veiculo == null || !veiculo.Exists() || veiculo.IsDead
                || !jogador.IsInVehicle(veiculo))
                return;

            if (veiculo.IsSeatFree(VehicleSeat.Driver))
                jogador.SetIntoVehicle(veiculo, VehicleSeat.Driver);
            Fala.Pedir(Texto.De("O volante é seu."));
        }

        private void PararVeiculo()
        {
            if (Veiculo != null && Veiculo.Exists() && Veiculo.Speed > VelocidadeDeParado)
                Veiculo.BringToHalt(DistanciaDaFreada, SeguraParadoPorS, false);
        }

        private void Descer()
        {
            Ped pessoa = Mordomo.Pessoa;
            if (!pessoa.IsInVehicle())
            {
                EmAndamento = false;
                _descendo = false;
                AoDescer();
                Mordomo.Seguir();
                return;
            }

            // No ar ele não desce: cairia.
            Vehicle veiculo = pessoa.CurrentVehicle;
            if (veiculo.IsInAir)
            {
                _descendoDesde = Game.GameTime;
                return;
            }

            // Porta encostada na parede: sai mesmo assim.
            if (Game.GameTime - _descendoDesde > LimiteParaDescerMs)
            {
                pessoa.Task.ClearAllImmediately();
            }
            else if (!_mandouDescer && veiculo.Speed <= VelocidadeDeParado)
            {
                _mandouDescer = true;
                pessoa.Task.LeaveVehicle();
            }
        }
    }
}

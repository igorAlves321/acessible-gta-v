using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O piloto a pé indo até um veículo vazio e entrando nele no volante. Numa garagem
    /// fechada, vai pela frente do portão, espera ele abrir e só então entra.
    /// </summary>
    internal sealed class PilotoAteOVeiculo : PilotoAPe
    {
        private const string NomeDaTarefaDeEntrar = "SCRIPT_TASK_ENTER_VEHICLE";

        /// <summary>De longe o portão ainda não está carregado, e não dá pra saber se tem um.</summary>
        private const float PertoPraVerOPortaoM = 40f;
        private const float PertoPraEntrarM = 8f;
        private const int EsperaPeloPortaoMs = 8000;
        private const int TempoPraEntrarMs = 20000;
        private const float PassoAoEntrar = 2f; // correndo

        private enum Passo { Indo, EsperandoOPortao, Entrando }

        private Vehicle _veiculo;
        private string _nome;
        private Passo _passo;
        private int _passoDesde;
        private bool _temPortao;
        private bool _chegou;

        public PilotoAteOVeiculo(CombateDoPiloto combate, Func<bool> temPressa) : base(() => true, combate, temPressa)
        {
        }

        /// <summary>Terminou sentado no volante.</summary>
        public bool Entrou { get; private set; }

        /// <summary>Aonde ele vai.</summary>
        public Vehicle Veiculo => _veiculo;

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        /// <summary>Só liga com um veículo escolhido.</summary>
        public override bool Serve(Vehicle veiculo) => false;

        public PilotoAteOVeiculo Com(Vehicle veiculo)
        {
            _veiculo = veiculo;
            _nome = Veiculos.Nome(veiculo);
            return this;
        }

        public override string RecusaDoDestino(Vector3? destino) => null;

        public override void Partir(Vector3? destino)
        {
            Entrou = _chegou = _temPortao = false;
            MudarPasso(Passo.Indo);
            base.Partir(PortaoOuVeiculo());
        }

        public override string MotivoPraParar()
        {
            if (_passo == Passo.Entrando && Jogador.IsInVehicle())
                return null;
            return _veiculo.Exists() ? base.MotivoPraParar() : Texto.De("{0} sumiu.", _nome);
        }

        public override FimDoPiloto Conferir()
        {
            switch (_passo)
            {
                case Passo.EsperandoOPortao: return EsperarOPortao();
                case Passo.Entrando: return ConferirAEntrada();
                default: return Ir();
            }
        }

        public override bool TarefaAindaEhMinha() =>
            _passo == Passo.Entrando ? TarefaDoJogo.EstaAtiva(Jogador, NomeDaTarefaDeEntrar) : base.TarefaAindaEhMinha();

        /// <summary>Andar de novo por causa de um tiro cancelaria a entrada.</summary>
        protected override bool PodeRefazerATarefa => _passo == Passo.Indo;

        protected override string FalaDaPartida(string ateLa)
        {
            string texto = Texto.De("Correndo até {0}. {1}. Pra assumir o controle, ande.", _nome, ateLa);
            return _temPortao ? texto + " " + Texto.De("Está numa garagem fechada, vou pelo portão.") : texto;
        }

        protected override FimDoPiloto Chegada()
        {
            _chegou = true;
            return null;
        }

        protected override FimDoPiloto SemCaminho() =>
            new FimDoPiloto(Texto.De("Não achei caminho até {0}. Parei. Você está no controle.", _nome));

        private Vector3 PortaoOuVeiculo()
        {
            Vector3 frente = Vector3.Zero;
            _temPortao = Jogador.Position.DistanceTo(_veiculo.Position) <= PertoPraVerOPortaoM
                && PortaoDaGaragem.TentarFrente(_veiculo, out frente);
            return _temPortao ? frente : _veiculo.Position;
        }

        private FimDoPiloto Ir()
        {
            float distancia = Jogador.Position.DistanceTo(_veiculo.Position);
            if (distancia <= PertoPraEntrarM && !PortaoDaGaragem.TemParedeAte(Jogador, _veiculo))
            {
                Entrar();
                return null;
            }

            if (!_temPortao && distancia <= PertoPraVerOPortaoM)
            {
                Vector3 destino = PortaoOuVeiculo();
                if (_temPortao)
                {
                    IrPara(destino);
                    Fala.Pedir(Texto.De("Está numa garagem fechada, vou pelo portão."));
                    return null;
                }
            }

            FimDoPiloto fim = base.Conferir();
            if (_chegou && _temPortao)
                MudarPasso(Passo.EsperandoOPortao);
            else if (_chegou)
                Entrar();
            return fim;
        }

        private FimDoPiloto EsperarOPortao()
        {
            if (!PortaoDaGaragem.TemParedeAte(Jogador, _veiculo))
            {
                Entrar();
                return null;
            }

            return Game.GameTime - _passoDesde > EsperaPeloPortaoMs
                ? new FimDoPiloto(Texto.De("O portão da garagem não abriu. Você está na frente dele, no controle."))
                : null;
        }

        private void Entrar()
        {
            MudarPasso(Passo.Entrando);
            Jogador.Task.EnterVehicle(_veiculo, VehicleSeat.Driver, TempoPraEntrarMs, PassoAoEntrar);
        }

        private FimDoPiloto ConferirAEntrada()
        {
            if (Jogador.IsInVehicle(_veiculo))
            {
                Entrou = true;
                return new FimDoPiloto(Texto.De("Você entrou em {0}.", _nome));
            }

            return Game.GameTime - _passoDesde > TempoPraEntrarMs
                ? new FimDoPiloto(Texto.De("Não consegui entrar em {0}. Você está no controle.", _nome))
                : null;
        }

        private void MudarPasso(Passo passo)
        {
            _passo = passo;
            _passoDesde = Game.GameTime;
        }
    }
}

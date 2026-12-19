using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>O mordomo pega o volante e leva o jogador, de passageiro, até o waypoint do mapa.</summary>
    internal sealed class ViagemComMordomo : ServicoDoMordomo
    {
        private const float DistanciaDeParada = 20f;
        private const float RaioDeChegada = 30f;

        // Maior que a espera de um sinal fechado comum.
        private const int ParadoAteRefazerMs = 20000;
        private const int MaximoDeTentativas = 3;

        private const float MudancaDeWaypoint = 30f;
        private const float VelocidadeParaTrocarDeBanco = 1f; // m/s
        private const int LimiteDaTrocaMs = 6000;

        private readonly RotaDeCarro _rota = new RotaDeCarro(DistanciaDeParada, RaioDeChegada,
            ParadoAteRefazerMs, VehicleDrivingFlags.DrivingModeStopForVehicles);

        private readonly Tentativas _tentativas = new Tentativas(MaximoDeTentativas);
        private readonly Func<Vector3?> _waypoint;
        private Ped _jogador;
        private Vector3 _destino;
        private bool _partiu;
        private int _pedidoEm;

        public ViagemComMordomo(Func<Vector3?> waypoint)
        {
            _waypoint = waypoint;
        }

        protected override string SituacaoDoTrabalho => _partiu && Veiculo.Exists()
            ? Texto.De("dirigindo, faltam {0}", TextoDeDistancia.MetrosOuQuilometros(_rota.DistanciaQueFalta))
            : Texto.De("pegando o volante");

        public void Partir(Seguranca mordomo)
        {
            Ped eu = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            Vector3? destino = _waypoint();
            string motivo = MotivoPraNaoPartir(eu, veiculo, destino);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _jogador = eu;
            _destino = destino.Value;
            _partiu = false;
            _pedidoEm = Game.GameTime;
            Comecar(mordomo, veiculo);
            mordomo.EntrarEmServico();
            Fala.Pedir(Texto.De("O mordomo vai pegar o volante."));
        }

        public void MudarVelocidade(float velocidadeMs)
        {
            if (EmAndamento && _partiu && AoVolante)
                _rota.MudarVelocidade(velocidadeMs);
        }

        protected override void Continuar()
        {
            if (!Veiculo.Exists() || Veiculo.IsDead)
                Terminar(Texto.De("O veículo quebrou."), PrioridadeDaFala.Critica);
            else if (!_jogador.IsInVehicle(Veiculo))
                Terminar(Texto.De("Você saiu do veículo. Viagem encerrada."));
            else if (!_partiu)
                TrocarDeBanco();
            else if (!AoVolante)
                Terminar(Texto.De("O mordomo perdeu o volante."), PrioridadeDaFala.Critica);
            else
                Dirigir();
        }

        protected override void AoPerderMordomo()
        {
            if (Veiculo.Exists() && _jogador.IsInVehicle(Veiculo))
                Fala.Pedir(Texto.De("O veículo está parando, sem motorista."), PrioridadeDaFala.Critica);
        }

        protected override void AoDescer()
        {
            if (!_jogador.Exists() || _jogador.IsDead || !Veiculo.Exists() || Veiculo.IsDead
                || !_jogador.IsInVehicle(Veiculo))
                return;

            if (Veiculo.IsSeatFree(VehicleSeat.Driver))
                _jogador.SetIntoVehicle(Veiculo, VehicleSeat.Driver);
            Fala.Pedir(Texto.De("O volante é seu."));
        }

        private static string MotivoPraNaoPartir(Ped eu, Vehicle veiculo, Vector3? destino)
        {
            if (destino == null)
                return Texto.De("Marque um waypoint no mapa primeiro.");
            if (veiculo == null)
                return Texto.De("Entre num veículo primeiro.");
            if (!Veiculos.EhDeRua(veiculo) || veiculo.ClassType == VehicleClass.Cycles || veiculo.PassengerCapacity < 1)
                return Texto.De("O mordomo não dirige este veículo.");

            Ped motorista = veiculo.Driver;
            if (motorista != null && motorista.Exists() && motorista != eu)
                return Texto.De("Já tem outra pessoa no volante.");

            return veiculo.Speed > VelocidadeParaTrocarDeBanco ? Texto.De("Pare o veículo pra trocar de lugar.") : null;
        }

        /// <summary>Um passo por vez, olhando como os bancos estão agora: os outros seguranças também entram e saem.</summary>
        private void TrocarDeBanco()
        {
            if (AoVolante)
                SairPraRua();
            else if (Game.GameTime - _pedidoEm > LimiteDaTrocaMs)
                Terminar(Texto.De("Não deu pra trocar de lugar com o mordomo."), PrioridadeDaFala.Critica);
            else if (Veiculo.Driver == _jogador)
                LiberarVolante();
            else if (Veiculo.IsSeatFree(VehicleSeat.Driver))
                Mordomo.Pessoa.SetIntoVehicle(Veiculo, VehicleSeat.Driver);
        }

        /// <summary>Passa o jogador pra um banco de passageiro.</summary>
        private void LiberarVolante()
        {
            VehicleSeat banco = Veiculos.BancoDePassageiroLivre(Veiculo);
            if (banco != VehicleSeat.None)
                _jogador.SetIntoVehicle(Veiculo, banco);
            else if (Mordomo.Pessoa.IsInVehicle(Veiculo))
                Mordomo.Pessoa.Task.ClearAllImmediately(); // sai e deixa o banco dele livre
            else
                Terminar(Texto.De("Não tem banco livre pra você. Mande um segurança embora."));
        }

        private void SairPraRua()
        {
            _partiu = true;
            _tentativas.Reiniciar(Veiculo.Position);
            _rota.Preparar(Mordomo.Pessoa, Veiculo);
            _rota.IrPara(_destino, Configuracao.Atual.Segurancas.VelocidadeDoMordomoMs);
            Fala.Pedir(Texto.De("Mordomo dirigindo pro waypoint. {0}.",
                TextoDeDistancia.MetrosOuQuilometros(_rota.DistanciaQueFalta)));
        }

        private void Dirigir()
        {
            TrocarDeDestinoSeMudou();

            AndamentoDaRota andamento = _rota.Conferir();
            if (andamento == AndamentoDaRota.Chegou)
                Terminar(Texto.De("Chegamos ao destino."), PrioridadeDaFala.Critica);
            else if (andamento == AndamentoDaRota.Refeita && _tentativas.PodeTentar(Veiculo.Position))
                Fala.Pedir(Texto.De("Recalculando a rota."));
            else if (andamento == AndamentoDaRota.Refeita)
                Terminar(Texto.De("O mordomo não consegue passar daqui. Faltam {0}.",
                    TextoDeDistancia.MetrosOuQuilometros(_rota.DistanciaQueFalta)), PrioridadeDaFala.Critica);
        }

        /// <summary>Sem waypoint, segue pro último: o jogo apaga ele ao chegar perto.</summary>
        private void TrocarDeDestinoSeMudou()
        {
            Vector3? novo = _waypoint();
            if (novo == null || Geometria.Distancia2D(novo.Value, _destino) <= MudancaDeWaypoint)
                return;

            _destino = novo.Value;
            _rota.IrPara(_destino, Configuracao.Atual.Segurancas.VelocidadeDoMordomoMs);
            Fala.Pedir(Texto.De("Novo destino. {0}.", TextoDeDistancia.MetrosOuQuilometros(_rota.DistanciaQueFalta)));
        }
    }
}

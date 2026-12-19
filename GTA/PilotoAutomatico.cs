using System;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Piloto automático de carro: o próprio jogo dirige até o waypoint do mapa,
    /// ou fica passeando pela cidade se não houver waypoint.
    /// Por enquanto só carro, moto e caminhão. Avião, helicóptero, barco e a pé
    /// ficam pra depois.
    /// </summary>
    public partial class ModPrincipal
    {
        private const float KmhPorMetroPorSegundo = 3.6f;
        private const int PassoDeVelocidadeKmh = 10;
        private const int VelocidadeMinimaKmh = 10;
        private const int VelocidadeMaximaKmh = 200;

        /// <summary>A tarefa do jogo para a uns 20 m antes do destino.</summary>
        private const float DistanciaDeParadaDaTarefa = 20f;

        /// <summary>Perto assim do destino e quase parado, conta como chegada.</summary>
        private const float RaioDeChegada = 30f;

        /// <summary>Se o waypoint mudar mais que isso, o piloto troca de destino.</summary>
        private const float MudancaDeWaypoint = 30f;

        private const int IntervaloDoPilotoMs = 500;
        private const int TempoParadoAteReplanejarMs = 8000;

        /// <summary>Respeita sinal, para pra carros e pedestres e contorna obstáculos.</summary>
        private static readonly int EstiloDoPiloto = (int)VehicleDrivingFlags.DrivingModeStopForVehicles;

        private bool _pilotoLigado;
        private Vehicle _pilotoVeiculo;
        private bool _pilotoTemDestino;
        private Vector3 _pilotoDestino;
        private int _pilotoProximaChecagem;
        private int _pilotoParadoDesde;

        private int _pilotoVelocidadeKmh = 50;

        private float PilotoVelocidadeMs => _pilotoVelocidadeKmh / KmhPorMetroPorSegundo;

        /// <summary>NumPad asterisco: liga ou desliga o piloto automático.</summary>
        private void AlternarPilotoAutomatico()
        {
            if (_pilotoLigado)
            {
                DesligarPiloto("Piloto automático desligado. Você está no controle.");
                return;
            }

            Ped jogador = Game.Player.Character;
            if (!jogador.IsInVehicle())
            {
                Fala.Pedir("Entre num carro pra usar o piloto automático.");
                return;
            }

            Vehicle veiculo = jogador.CurrentVehicle;
            if (veiculo.Driver != jogador)
            {
                Fala.Pedir("Sente no banco do motorista pra usar o piloto automático.");
                return;
            }

            if (!EhVeiculoDeRua(veiculo))
            {
                Fala.Pedir("Por enquanto o piloto automático só funciona em carro, moto e caminhão.");
                return;
            }

            // Deixa o motorista (o próprio jogador) dirigindo bem e sem afobação.
            Function.Call(Hash.SET_DRIVER_ABILITY, jogador, 1f);
            Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, jogador, 0.5f);

            _pilotoVeiculo = veiculo;
            _pilotoLigado = true;
            _pilotoParadoDesde = 0;
            _pilotoProximaChecagem = Game.GameTime + IntervaloDoPilotoMs;

            if (TentarLerWaypoint(out Vector3 destino))
            {
                IrPara(jogador, veiculo, destino);
                float distancia = Distancia2D(jogador.Position, destino);
                Fala.Pedir("Piloto automático indo pro waypoint a " + _pilotoVelocidadeKmh
                    + " quilômetros por hora. " + FalarDistancia(distancia) + ".");
            }
            else
            {
                Passear(jogador, veiculo);
                Fala.Pedir("Piloto automático passeando a " + _pilotoVelocidadeKmh
                    + " quilômetros por hora. Marque um waypoint pra ir a um lugar.");
            }

            Log.Info("Piloto automático ligado. Destino: " + (_pilotoTemDestino ? _pilotoDestino.ToString() : "nenhum"));
        }

        /// <summary>Seta direita: mais rápido. Só faz algo com o piloto ligado.</summary>
        private void AumentarVelocidadeDoPiloto() => MudarVelocidadeDoPiloto(+PassoDeVelocidadeKmh);

        /// <summary>Seta esquerda: mais devagar. Só faz algo com o piloto ligado.</summary>
        private void DiminuirVelocidadeDoPiloto() => MudarVelocidadeDoPiloto(-PassoDeVelocidadeKmh);

        private void MudarVelocidadeDoPiloto(int passoKmh)
        {
            // As setas também mexem no celular do jogo: fora do piloto, o mod fica quieto.
            if (!_pilotoLigado)
                return;

            int nova = Math.Max(VelocidadeMinimaKmh, Math.Min(VelocidadeMaximaKmh, _pilotoVelocidadeKmh + passoKmh));
            if (nova == _pilotoVelocidadeKmh)
            {
                Fala.Pedir(passoKmh > 0 ? "Velocidade máxima." : "Velocidade mínima.");
                return;
            }

            _pilotoVelocidadeKmh = nova;
            Function.Call(Hash.SET_DRIVE_TASK_CRUISE_SPEED, Game.Player.Character, PilotoVelocidadeMs);
            Fala.Pedir(nova + " quilômetros por hora.");
        }

        /// <summary>Chamado a cada tick. Confere chegada, saída do carro e carro travado.</summary>
        private void TickPilotoAutomatico()
        {
            if (!_pilotoLigado || Game.GameTime < _pilotoProximaChecagem)
                return;

            _pilotoProximaChecagem = Game.GameTime + IntervaloDoPilotoMs;

            Ped jogador = Game.Player.Character;
            if (_pilotoVeiculo == null || !_pilotoVeiculo.Exists() || _pilotoVeiculo.IsDead)
            {
                DesligarPiloto("Piloto automático desligado. O carro quebrou.");
                return;
            }

            if (!jogador.IsInVehicle(_pilotoVeiculo) || _pilotoVeiculo.Driver != jogador)
            {
                DesligarPiloto("Piloto automático desligado. Você saiu do banco do motorista.");
                return;
            }

            // Waypoint novo no meio do caminho: troca de destino.
            if (TentarLerWaypoint(out Vector3 waypoint)
                && (!_pilotoTemDestino || Distancia2D(waypoint, _pilotoDestino) > MudancaDeWaypoint))
            {
                IrPara(jogador, _pilotoVeiculo, waypoint);
                Fala.Pedir("Novo destino. " + FalarDistancia(Distancia2D(jogador.Position, waypoint)) + ".");
                return;
            }

            if (!_pilotoTemDestino)
                return;

            float distancia = Distancia2D(jogador.Position, _pilotoDestino);
            float velocidade = _pilotoVeiculo.Speed;

            if (distancia <= RaioDeChegada && velocidade < 1.5f)
            {
                DesligarPiloto("Chegou ao destino. Você está no controle.", PrioridadeDaFala.Critica);
                return;
            }

            // Parado longe do destino por muito tempo: manda a tarefa de novo.
            if (velocidade < 0.5f)
            {
                if (_pilotoParadoDesde == 0)
                {
                    _pilotoParadoDesde = Game.GameTime;
                }
                else if (Game.GameTime - _pilotoParadoDesde > TempoParadoAteReplanejarMs)
                {
                    _pilotoParadoDesde = 0;
                    jogador.Task.ClearAll();
                    IrPara(jogador, _pilotoVeiculo, _pilotoDestino);
                    Fala.Pedir("Recalculando a rota.");
                    Log.Info("Piloto parado há muito tempo. Tarefa refeita a " + distancia.ToString("F0") + " m do destino.");
                }
            }
            else
            {
                _pilotoParadoDesde = 0;
            }
        }

        private void IrPara(Ped motorista, Vehicle veiculo, Vector3 destino)
        {
            _pilotoTemDestino = true;
            _pilotoDestino = destino;
            _pilotoParadoDesde = 0;

            Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE,
                motorista, veiculo, destino.X, destino.Y, destino.Z,
                PilotoVelocidadeMs, EstiloDoPiloto, DistanciaDeParadaDaTarefa);
        }

        private void Passear(Ped motorista, Vehicle veiculo)
        {
            _pilotoTemDestino = false;
            Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, motorista, veiculo, PilotoVelocidadeMs, EstiloDoPiloto);
        }

        private void DesligarPiloto(string aviso, PrioridadeDaFala prioridade = PrioridadeDaFala.Informativa)
        {
            _pilotoLigado = false;
            _pilotoTemDestino = false;
            _pilotoVeiculo = null;

            Ped jogador = Game.Player.Character;
            if (jogador.Exists())
                jogador.Task.ClearAll();

            Fala.Pedir(aviso, prioridade);
            Log.Info(aviso);
        }

        /// <summary>Posição do waypoint do mapa, com a altura do chão.</summary>
        private static bool TentarLerWaypoint(out Vector3 posicao)
        {
            posicao = Vector3.Zero;
            if (!Game.IsWaypointActive)
                return false;

            posicao = World.WaypointPosition;
            float chao = World.GetGroundHeight(new Vector2(posicao.X, posicao.Y));
            if (chao > 0f)
                posicao.Z = chao;

            return true;
        }

        private static bool EhVeiculoDeRua(Vehicle veiculo)
        {
            switch (veiculo.ClassType)
            {
                case VehicleClass.Boats:
                case VehicleClass.Helicopters:
                case VehicleClass.Planes:
                case VehicleClass.Trains:
                    return false;
                default:
                    return true;
            }
        }

        private static float Distancia2D(Vector3 a, Vector3 b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static string FalarDistancia(float metros)
        {
            if (metros < 1000f)
                return ((int)Math.Round(metros)) + " metros";

            string km = (metros / 1000f).ToString("0.#", PtBr);
            return km + (km == "1" ? " quilômetro" : " quilômetros");
        }
    }
}

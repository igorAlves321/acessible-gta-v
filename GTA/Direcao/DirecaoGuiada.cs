using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Modo Guiado: o piloto do jogo vira o volante, segue a rua e faz as curvas
    /// até o waypoint (sem waypoint, passeia pelas ruas). O jogador só cuida dos
    /// pedais: o acelerador diz a velocidade, soltar ou frear faz o piloto parar.
    ///
    /// Mexer no volante, ou segurar o freio parado pra dar ré, devolve o carro ao
    /// jogador; largando os dois por um tempo, o piloto pega de novo.
    /// </summary>
    public partial class ModPrincipal
    {
        // Acelerador no fundo é a velocidade do estilo do piloto; abaixo disso, a fração dela.
        private const float AceleradorMinimo = 0.05f;
        private const float FreioQueConta = 0.1f;

        // Mexer pouco no analógico acontece sem querer: só uma virada clara tira o piloto.
        private const float VolanteQueConta = 0.5f;

        // Parado e segurando o freio esse tempo, o jogador quer dar ré.
        private const float VelocidadeParadoGuiada = 1f; // m/s
        private const int FreioParadoPraReMs = 1500;

        // Sem mexer no volante nem dar ré esse tempo, o piloto volta.
        private const int LargouParaVoltarMs = 2000;

        // A tarefa do jogo só precisa de outra velocidade quando a diferença se sente.
        private const float MudancaDeVelocidadeQueConta = 0.5f; // m/s

        // A rota é conferida de tempos em tempos, não por frame.
        private const int ConferenciaDaRotaGuiadaMs = 500;

        // Igual ao piloto automático: a tarefa do jogo para a uns metros do ponto.
        private const float ParadaDaRotaGuiada = 15f; // metros
        private const float ChegadaDaRotaGuiada = 25f; // metros

        private readonly RotaDeCarro _rotaGuiada = new RotaDeCarro(
            ParadaDaRotaGuiada, ChegadaDaRotaGuiada, int.MaxValue, VehicleDrivingFlags.None);
        private readonly Persistencia _freioParadoGuiada = new Persistencia();
        private readonly Persistencia _largouOVolante = new Persistencia();
        private readonly Intervalo _conferenciaDaRotaGuiada = new Intervalo(ConferenciaDaRotaGuiadaMs);

        /// <summary>O piloto está com o volante agora.</summary>
        private bool _guiadaNoVolante;

        /// <summary>O jogador pegou o carro de volta e o piloto espera ele largar.</summary>
        private bool _guiadaComOJogador;

        /// <summary>O jogador pediu pra sair: o piloto não pega de novo até ele estar fora.</summary>
        private bool _saindoDoCarroGuiado;

        private Vector3? _destinoDaGuiada;
        private bool _guiadaChegou;
        private float _velocidadeDaGuiada = -1f;

        private bool ModoGuiadoLigado =>
            _config.ModoDoAssistenteDeDirecao == ModoDoAssistente.Guiado && !_encostando;

        /// <summary>
        /// Roda o modo Guiado. Devolve true se ele cuidou do frame, e aí o resto do
        /// assistente fica parado: quem dirige é o piloto do jogo, e ele já desvia.
        /// </summary>
        private bool TickDirecaoGuiada()
        {
            if (!ModoGuiadoLigado)
            {
                SoltarDirecaoGuiada(devolverAoJogador: !_pilotoLigado);
                return false;
            }

            ZerarAssistente();
            Vehicle veiculo = _pilotoLigado ? null : CarroQueOJogadorDirige();
            if (veiculo == null)
            {
                // Ligando o piloto automático, a tarefa agora é dele: não pode ser apagada.
                SoltarDirecaoGuiada(devolverAoJogador: false);
                _guiadaComOJogador = false;
                _saindoDoCarroGuiado = false;
                return true;
            }

            if (_saindoDoCarroGuiado)
                return true;

            Ped jogador = Game.Player.Character;
            if (_guiadaNoVolante && Game.IsControlJustPressed(Control.VehicleExit))
            {
                SoltarDirecaoGuiada(devolverAoJogador: true);
                jogador.Task.LeaveVehicle();
                _saindoDoCarroGuiado = true;
                return true;
            }

            if (JogadorQuerODirigir(veiculo))
            {
                if (_guiadaNoVolante)
                {
                    SoltarDirecaoGuiada(devolverAoJogador: true);
                    Fala.Pedir(Texto.De("Volante com você."));
                }
                _guiadaComOJogador = true;
                return true;
            }

            bool largou = _largouOVolante.Durou(true, Game.GameTime, LargouParaVoltarMs);
            if (_guiadaComOJogador && !largou)
                return true;

            if (!_guiadaNoVolante)
                PegarODirigirGuiado(jogador, veiculo);

            AplicarPedaisNaGuiada();
            if (_conferenciaDaRotaGuiada.Passou(Game.GameTime))
                ConferirRotaGuiada(jogador, veiculo);
            return true;
        }

        /// <summary>Virando o volante, ou parado segurando o freio pra dar ré.</summary>
        private bool JogadorQuerODirigir(Vehicle veiculo)
        {
            bool virando = Math.Abs(Game.GetControlValueNormalized(Control.VehicleMoveLeftRight)) > VolanteQueConta;
            float velocidadeFrente = Vector3.Dot(veiculo.Velocity, veiculo.ForwardVector);
            bool parado = Math.Abs(velocidadeFrente) < VelocidadeParadoGuiada;
            bool freando = Game.GetControlValueNormalized(Control.VehicleBrake) > FreioQueConta;
            bool querRe = _freioParadoGuiada.Durou(parado && freando, Game.GameTime, FreioParadoPraReMs);
            bool deRe = velocidadeFrente < -VelocidadeParadoGuiada;

            bool quer = virando || querRe || deRe;
            if (quer)
                _largouOVolante.Zerar();
            return quer;
        }

        private void PegarODirigirGuiado(Ped jogador, Vehicle veiculo)
        {
            EstiloDoPiloto estilo = _config.Direcao.EstiloDoPiloto;
            _rotaGuiada.Preparar(jogador, veiculo);
            if (EstilosDoPiloto.DirigeComoPiloto(estilo))
                RotaDeCarro.PrepararPiloto(jogador);
            _rotaGuiada.MudarEstilo(EstilosDoPiloto.Bandeiras(estilo)
                | EstilosDoPiloto.OpcoesDeCaminho(_config.Direcao));

            _velocidadeDaGuiada = VelocidadePelosPedais();
            DarRotaGuiada(LerWaypoint());
            _guiadaNoVolante = true;
            bool voltou = _guiadaComOJogador;
            _guiadaComOJogador = false;
            Fala.Pedir(voltou ? Texto.De("Piloto no volante.")
                : Texto.De("Piloto no volante. Acelere pra andar, solte pra parar."));
        }

        /// <summary>Waypoint marcado: vai até ele. Sem waypoint, passeia seguindo as ruas.</summary>
        private void DarRotaGuiada(Vector3? waypoint)
        {
            _destinoDaGuiada = waypoint;
            _guiadaChegou = false;
            if (waypoint.HasValue)
                _rotaGuiada.IrPara(waypoint.Value, _velocidadeDaGuiada);
            else
                _rotaGuiada.Passear(_velocidadeDaGuiada);
        }

        /// <summary>Acelerador no fundo é a velocidade do estilo; solto ou freando, zero.</summary>
        private float VelocidadePelosPedais()
        {
            if (Game.GetControlValueNormalized(Control.VehicleBrake) > FreioQueConta)
                return 0f;

            float acelerador = Game.GetControlValueNormalized(Control.VehicleAccelerate);
            if (acelerador < AceleradorMinimo)
                return 0f;

            float maximaMs = EstilosDoPiloto.VelocidadeInicialKmh(_config.Direcao.EstiloDoPiloto)
                / TextoDeVelocidade.KmhPorMetroPorSegundo;
            return Numeros.Limitar01(acelerador) * maximaMs;
        }

        private void AplicarPedaisNaGuiada()
        {
            float velocidade = VelocidadePelosPedais();
            if (Math.Abs(velocidade - _velocidadeDaGuiada) < MudancaDeVelocidadeQueConta)
                return;

            _velocidadeDaGuiada = velocidade;
            _rotaGuiada.MudarVelocidade(velocidade);
        }

        /// <summary>Waypoint novo, tarefa perdida ou chegada: dá a rota de novo e fala o que mudou.</summary>
        private void ConferirRotaGuiada(Ped jogador, Vehicle veiculo)
        {
            Vector3? waypoint = LerWaypoint();
            bool trocouDestino = waypoint.HasValue != _destinoDaGuiada.HasValue
                || (waypoint.HasValue && Geometria.Distancia2D(waypoint.Value, _destinoDaGuiada.Value) > MudancaDeWaypoint);
            if (trocouDestino)
            {
                DarRotaGuiada(waypoint);
                Fala.Pedir(waypoint.HasValue ? Texto.De("Piloto indo pro waypoint.") : Texto.De("Sem waypoint. O piloto segue a rua."));
                return;
            }

            if (_destinoDaGuiada.HasValue && !_guiadaChegou
                && Geometria.Distancia2D(veiculo.Position, _destinoDaGuiada.Value) <= ChegadaDaRotaGuiada)
            {
                _guiadaChegou = true;
                Fala.Pedir(Texto.De("Chegou no waypoint."));
                return;
            }

            bool tarefaAtiva = TarefaDoJogo.EstaAtiva(jogador, "SCRIPT_TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE")
                || TarefaDoJogo.EstaAtiva(jogador, "SCRIPT_TASK_VEHICLE_DRIVE_WANDER");
            if (!tarefaAtiva && !_guiadaChegou)
            {
                Log.Info("Direção guiada: a tarefa de dirigir acabou sozinha, dando de novo.");
                DarRotaGuiada(_destinoDaGuiada);
            }
        }

        /// <summary>
        /// Tira o piloto do volante. Só apaga a tarefa do jogador quando o carro
        /// volta pra ele: se o piloto automático pegou, a tarefa agora é dele.
        /// </summary>
        private void SoltarDirecaoGuiada(bool devolverAoJogador)
        {
            if (!_guiadaNoVolante)
                return;

            _guiadaNoVolante = false;
            _velocidadeDaGuiada = -1f;
            _freioParadoGuiada.Zerar();
            _largouOVolante.Zerar();

            Ped jogador = Game.Player.Character;
            if (jogador == null || !jogador.Exists())
                return;

            RotaDeCarro.PrepararMotorista(jogador);
            if (devolverAoJogador)
                jogador.Task.ClearAll();
        }
    }
}

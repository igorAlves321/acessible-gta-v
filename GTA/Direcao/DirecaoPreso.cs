using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Carro preso: o jogador acelera e não sai do lugar. Diz o que está na frente
    /// e sugere a saída. Não mexe no carro nem teleporta. Se é o próprio mod que
    /// segura o carro (trânsito parado, caminho bloqueado), ele não está preso.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int TempoPresoMs = 3000;
        private const int IntervaloEntreAvisosDePresoMs = 10000;

        /// <summary>Mais longe que isso, o que está na frente não é o que prende o carro.</summary>
        private const float DistanciaDoQuePrende = 6f;

        private readonly Persistencia _preso = new Persistencia();
        private int _proximoAvisoDePreso;

        /// <summary>Neste frame, o mod tirou o acelerador pra respeitar um limite de velocidade.</summary>
        private bool _modLimitou;

        private void AvisarSePreso(Vehicle veiculo, float velocidade)
        {
            // "Caminho bloqueado à frente" acabou de explicar: espera antes de falar outra coisa.
            if (_segurando)
                _proximoAvisoDePreso = Game.GameTime + IntervaloEntreAvisosDePresoMs;

            bool modSegurando = _segurando || _modLimitou;
            bool vigiando = _config.Direcao.AvisarCarroPreso
                && _config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Desligado
                && !_encostando && !MenuDePausaAberto;
            bool preso = vigiando && !modSegurando && velocidade < VelocidadeParadoAssistente
                && veiculo.IsEngineRunning && JogadorQuerAndar();

            int agora = Game.GameTime;
            if (!_preso.Durou(preso, agora, TempoPresoMs) || agora < _proximoAvisoDePreso)
                return;

            _proximoAvisoDePreso = agora + IntervaloEntreAvisosDePresoMs;
            Fala.Pedir("O carro não sai do lugar. " + OQuePrendeOCarro(veiculo));
        }

        /// <summary>Acelerando sem frear nem puxar o freio de mão: senão é ele que está segurando o carro.</summary>
        private bool JogadorQuerAndar()
        {
            bool acelerando = JogadorAcelerando() || Game.IsControlPressed(Control.VehicleAccelerate);
            return acelerando && !_freio.JogadorFreando && !Game.IsControlPressed(Control.VehicleHandbrake);
        }

        private string OQuePrendeOCarro(Vehicle veiculo)
        {
            if (!veiculo.IsOnAllWheels)
                return "Tem roda fora do chão. Tente dar ré.";

            bool temAlgo = Game.GameTime <= _resultadoValidoAte && _distanciaAoObstaculo <= DistanciaDoQuePrende;
            if (!temAlgo)
                return "Não achei nada na frente. Pode ser algo baixo, como um meio-fio. Tente dar ré.";

            string distancia = ", a " + TextoDeDistancia.Metros(_distanciaAoObstaculo) + ". ";
            switch (_entidadeDaFrente)
            {
                case Vehicle _: return "Na frente: veículo" + distancia + "Espere, ou dê ré e desvie.";
                case Ped _: return "Na frente: pessoa" + distancia + "Espere, ou dê ré e desvie.";
                case Prop _: return "Na frente: objeto" + distancia + "Dê ré e desvie.";
                default: return "Na frente: parede ou barreira" + distancia + "Dê ré e desvie.";
            }
        }
    }
}

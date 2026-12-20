using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Carro preso: o jogador acelera e não sai do lugar. Diz o que está na frente
    /// e sugere a saída. Não mexe no carro nem teleporta; do segundo aviso seguido
    /// em diante, lembra do "Levar o carro pra rua". Se é o próprio mod que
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

        /// <summary>Avisos sem o carro sair do lugar entre um e outro. Volta a zero quando ele anda.</summary>
        private int _avisosSeguidosDePreso;

        /// <summary>Neste frame, o mod tirou o acelerador pra respeitar um limite de velocidade.</summary>
        private bool _modLimitou;

        private void AvisarSePreso(Vehicle veiculo, float velocidade)
        {
            // "Caminho bloqueado à frente" acabou de explicar: espera antes de falar outra coisa.
            if (_segurando)
                _proximoAvisoDePreso = Game.GameTime + IntervaloEntreAvisosDePresoMs;

            bool modSegurando = _segurando || _modLimitou || _chaoSegurando;
            bool vigiando = _config.Direcao.AvisarCarroPreso
                && _config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Desligado
                && !_encostando && !MenuDePausaAberto;
            bool preso = vigiando && !modSegurando && velocidade < VelocidadeParadoAssistente
                && veiculo.IsEngineRunning && JogadorQuerAndar();

            if (velocidade > VelocidadeParadoAssistente)
                _avisosSeguidosDePreso = 0;

            int agora = Game.GameTime;
            if (!_preso.Durou(preso, agora, TempoPresoMs) || agora < _proximoAvisoDePreso)
                return;

            _proximoAvisoDePreso = agora + IntervaloEntreAvisosDePresoMs;
            _avisosSeguidosDePreso++;
            string texto = Texto.De("O carro não sai do lugar.") + " " + OQuePrendeOCarro(veiculo);
            if (_avisosSeguidosDePreso >= 2)
                texto += " " + Texto.De("Se não sair, use Levar o carro pra rua.");
            Fala.Pedir(texto);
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
                return Texto.De("Tem roda fora do chão. Tente dar ré.");

            bool temAlgo = Game.GameTime <= _resultadoValidoAte && _distanciaAoObstaculo <= DistanciaDoQuePrende;
            if (!temAlgo)
                return Texto.De("Não achei nada na frente. Pode ser algo baixo, como um meio-fio. Tente dar ré.");

            string distancia = TextoDeDistancia.Metros(_distanciaAoObstaculo);
            switch (_entidadeDaFrente)
            {
                case Vehicle _: return Texto.De("Na frente: veículo, a {0}. Espere, ou dê ré e desvie.", distancia);
                case Ped _: return Texto.De("Na frente: pessoa, a {0}. Espere, ou dê ré e desvie.", distancia);
                case Prop _: return Texto.De("Na frente: objeto, a {0}. Dê ré e desvie.", distancia);
                default: return Texto.De("Na frente: parede ou barreira, a {0}. Dê ré e desvie.", distancia);
            }
        }
    }
}

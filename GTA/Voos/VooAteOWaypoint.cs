using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Voo até o waypoint: da pista mais perto do jogador até a pista mais perto
    /// do waypoint e, depois do pouso, um carro do lado do avião com o piloto
    /// automático levando o resto do caminho.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Mais perto que isso da pista, o waypoint fica a pé: um carro só atrapalharia.</summary>
        private const float WaypointAPe = 300f;

        private Vector3? _destinoPorTerra;
        private CarroNaPista _carroNaPista;
        private bool _carroEntregue;

        /// <summary>O carro criado depois do pouso. Sai do mod quando o jogador desce dele.</summary>
        private Vehicle _carroDoVoo;

        private void PedirVooAteOWaypoint()
        {
            Vector3? waypoint = LerWaypoint();
            string motivo = MotivoPraNaoVoar() ?? MotivoDoWaypoint(waypoint);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            (Pista origem, Pista destino) = PistasDoVooAte(waypoint.Value);
            if (origem == null)
            {
                Fala.Pedir(Texto.De("Nenhuma pista confere com o mapa do jogo. Não dá pra voar agora."));
                return;
            }

            if (origem.Nome == destino.Nome)
            {
                Fala.Pedir(Texto.De("A pista mais perto do waypoint é a mesma que a mais perto de você, {0}. Vá de carro.",
                    origem.NomeFalado));
                return;
            }

            Fala.Pedir(Texto.De("Voo até o waypoint: de {0} pra {1}, e de lá de carro.", origem.NomeFalado, destino.NomeFalado));
            ComecarVoo(new VooDeAviao(origem, destino, _config.Voos.JogadorPilota, TeleporteDoJogador.Iniciar,
                () => TeleporteDoJogador.EmAndamento), waypoint);
        }

        /// <summary>A pista mais perto do jogador e a mais perto do waypoint. As duas null se nenhuma passou.</summary>
        private (Pista origem, Pista destino) PistasDoVooAte(Vector3 waypoint)
        {
            return (_pistas.MaisPerto(Game.Player.Character.Position), _pistas.MaisPerto(waypoint));
        }

        /// <summary>Por que não dá pra ir até o waypoint, pronto pra falar, ou null.</summary>
        private string MotivoDoWaypoint(Vector3? waypoint)
        {
            if (waypoint == null)
                return Texto.De("Marque um waypoint no mapa primeiro.");
            if (!_pistas.Pronto)
                return Texto.De("Ainda estou conferindo as pistas no mapa do jogo. Tente de novo daqui a pouco.");

            return Agua.CobreOChao(waypoint.Value) ? Texto.De("O waypoint está na água. Marque um lugar em terra.") : null;
        }

        /// <summary>Pousou: desce na pista ou, num voo até o waypoint longe dela, segue de carro.</summary>
        private void AoPousar()
        {
            Vector3 aqui = _voo.Tripulacao.Aeronave.Position;
            if (_destinoPorTerra == null || _voo.Desviado)
            {
                _voo.Desembarcar();
                return;
            }

            float falta = Geometria.Distancia2D(aqui, _destinoPorTerra.Value);
            if (falta <= WaypointAPe)
            {
                Fala.Pedir(Texto.De("O waypoint fica a {0}, dá pra ir a pé.", TextoDePosicao.NoChaoAte(_destinoPorTerra.Value)));
                _voo.Desembarcar();
                return;
            }

            _carroNaPista = new CarroNaPista();
            _carroNaPista.Comecar();
            Fala.Pedir(Texto.De("Faltam {0} até o waypoint. Preparando um carro.", TextoDeDistancia.MetrosOuQuilometros(falta)));
        }

        /// <summary>True enquanto o carro do pouso está sendo preparado ou entregue: o voo espera.</summary>
        private bool ConduzirCarroNaPista()
        {
            if (_carroEntregue)
            {
                // Um tick depois de o jogador ir pro carro: ele já não está no avião, que pode sumir.
                _carroEntregue = false;
                _voo.Largar();
                _voo = null;
                return true;
            }

            if (_carroNaPista == null)
                return false;

            switch (_carroNaPista.Conferir(_voo.Tripulacao))
            {
                case AndamentoDoCarro.Pronto:
                    EntregarCarro(_carroNaPista.Carro);
                    break;
                case AndamentoDoCarro.Falhou:
                    Fala.Pedir(_carroNaPista.Motivo + " " + Texto.De("Você desce aqui."), PrioridadeDaFala.Critica);
                    _carroNaPista = null;
                    _voo.Desembarcar();
                    break;
            }

            return true;
        }

        private void EntregarCarro(Vehicle carro)
        {
            _carroNaPista = null;
            _carroEntregue = true;
            _carroDoVoo = carro;

            if (LerWaypoint() == null)
            {
                Fala.Pedir(Texto.De("Você está ao volante. Marque um waypoint e ligue o piloto automático."), PrioridadeDaFala.Critica);
                return;
            }

            Fala.Pedir(Texto.De("Você está ao volante. O piloto automático leva você até o waypoint."), PrioridadeDaFala.Critica);
            LigarPiloto();
        }

        private void LargarCarroNaPista()
        {
            _carroNaPista?.Largar();
            _carroNaPista = null;
            _carroEntregue = false;
        }

        /// <summary>Com o jogador fora do carro, ele volta a ser do jogo. Morte, prisão, troca, cena ou missão o apagam.</summary>
        private void ConferirCarroDoVoo()
        {
            if (_carroDoVoo == null)
                return;

            if (_interrupcaoDoVoo.Motivo() != null)
                SoltarCarroDoVoo();
            else if (!_carroDoVoo.Exists() || !Game.Player.Character.IsInVehicle(_carroDoVoo))
                DevolverCarroDoVoo();
        }

        private void DevolverCarroDoVoo()
        {
            if (_carroDoVoo != null && _carroDoVoo.Exists())
                _carroDoVoo.MarkAsNoLongerNeeded();
            _carroDoVoo = null;
        }

        private void SoltarCarroDoVoo()
        {
            Vehicle carro = _carroDoVoo;
            _carroDoVoo = null;
            Descarte.VeiculoCriado(carro);
        }
    }
}

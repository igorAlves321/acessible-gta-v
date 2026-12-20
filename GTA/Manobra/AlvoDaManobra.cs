using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Do que o guia de manobra mede a distância.</summary>
    public enum TipoDoAlvoDaManobra
    {
        /// <summary>Um ponto do mapa (marcador ou waypoint). Medido na frente de quem dirige.</summary>
        Ponto,

        /// <summary>Uma pessoa, que pode andar ou estar pendurada (o Jimmy no mastro). Medido como um ponto.</summary>
        Pessoa,

        /// <summary>Um veículo, parado ou andando: medido pela linha e pelo tamanho dele.</summary>
        Veiculo,
    }

    /// <summary>
    /// O alvo do guia de manobra: um marcador, o waypoint, uma pessoa ou um veículo.
    /// Lê a posição de novo a cada medida, porque o alvo pode andar.
    /// </summary>
    public sealed class AlvoDaManobra
    {
        private readonly Blip _marcador;
        private readonly Entity _entidade;
        private readonly bool _ehWaypoint;

        private AlvoDaManobra(string nome, Blip marcador, Entity entidade, bool ehWaypoint)
        {
            Nome = nome;
            _marcador = marcador;
            _entidade = entidade;
            _ehWaypoint = ehWaypoint;

            if (entidade is Vehicle)
                Tipo = TipoDoAlvoDaManobra.Veiculo;
            else if (entidade is Ped)
                Tipo = TipoDoAlvoDaManobra.Pessoa;
            else
                Tipo = TipoDoAlvoDaManobra.Ponto;
        }

        /// <summary>Como falar o alvo: "Lamar", "Caminhão-cegonha", "Destino amarelo".</summary>
        public string Nome { get; }

        public TipoDoAlvoDaManobra Tipo { get; }

        /// <summary>
        /// O veículo a medir, ou null se o alvo não é um veículo. Se ele puxa um reboque,
        /// é o reboque: a rampa do caminhão-cegonha e a porta do baú ficam atrás dele.
        /// </summary>
        public Vehicle VeiculoDaMedida()
        {
            if (!(_entidade is Vehicle veiculo))
                return null;

            int reboque = Veiculos.ReboqueDe(veiculo);
            if (reboque == 0)
                return veiculo;

            var doReboque = Entity.FromHandle(reboque) as Vehicle;
            return doReboque != null && doReboque.Exists() ? doReboque : veiculo;
        }

        /// <summary>Alvo de um marcador do mapa: segue a pessoa ou o veículo dele, se tiver.</summary>
        public static AlvoDaManobra DoMarcador(Blip marcador, string nome)
        {
            Entity dono = marcador.Entity;
            bool donoValido = dono != null && dono.Exists() && (dono is Vehicle || dono is Ped);
            return new AlvoDaManobra(nome, marcador, donoValido ? dono : null, false);
        }

        public static AlvoDaManobra DoWaypoint() => new AlvoDaManobra(Texto.De("Waypoint"), null, null, true);

        /// <summary>Alvo de um veículo sem marcador, como um trem ou um caminhão andando.</summary>
        public static AlvoDaManobra DoVeiculo(Vehicle veiculo, string nome) => new AlvoDaManobra(nome, null, veiculo, false);

        /// <summary>Se o alvo ainda está no jogo. Marcador que sumiu costuma ser a missão que andou.</summary>
        public bool Existe()
        {
            if (_entidade != null)
                return _entidade.Exists() && (_marcador == null || _marcador.Exists());
            if (_ehWaypoint)
                return Game.IsWaypointActive;
            return _marcador != null && _marcador.Exists();
        }

        /// <summary>Onde o alvo está agora. Do waypoint, a altura pode vir zero: o guia mede no chão.</summary>
        public Vector3 Posicao()
        {
            if (_entidade != null)
                return _entidade.Position;
            return _ehWaypoint ? World.WaypointPosition : _marcador.Position;
        }

        /// <summary>Se o alvo é aquele veículo ou aquela pessoa.</summary>
        public bool Eh(Entity entidade) => _entidade != null && entidade != null && _entidade.Handle == entidade.Handle;

        /// <summary>Se os dois apontam pra mesma coisa: o mesmo marcador, a mesma entidade ou os dois o waypoint.</summary>
        public bool MesmoQue(AlvoDaManobra outro)
        {
            if (outro == null)
                return false;
            if (_ehWaypoint || outro._ehWaypoint)
                return _ehWaypoint && outro._ehWaypoint;
            if (_marcador != null && outro._marcador != null)
                return _marcador.Handle == outro._marcador.Handle;
            return Eh(outro._entidade);
        }
    }
}

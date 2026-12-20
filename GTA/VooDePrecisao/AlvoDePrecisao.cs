using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Pra onde o voo de precisão guia: um ponto e, quando o marcador é de uma
    /// coisa (um carro, um avião), a própria coisa, que pode andar.
    /// </summary>
    internal sealed class AlvoDePrecisao
    {
        public AlvoDePrecisao(string nome, Vector3 ponto, Entity coisa)
        {
            Nome = nome;
            _ponto = ponto;
            Coisa = coisa;
        }

        private readonly Vector3 _ponto;

        /// <summary>Já traduzido, pra falar.</summary>
        public string Nome { get; }

        /// <summary>A coisa marcada, ou null quando o alvo é só um ponto do mapa.</summary>
        public Entity Coisa { get; }

        public bool Existe => Coisa == null || Coisa.Exists();

        /// <summary>Onde o alvo está agora: a coisa anda, o ponto não.</summary>
        public Vector3 Posicao => Coisa != null && Coisa.Exists() ? Coisa.Position : _ponto;

        /// <summary>
        /// A altura (Z) de cima do alvo: o teto da coisa marcada ou, num ponto do
        /// mapa, o chão exato (com prédios) quando o cenário de lá está carregado.
        /// </summary>
        public float Topo
        {
            get
            {
                if (Coisa != null && Coisa.Exists())
                {
                    var (_, maximo) = Coisa.Model.Dimensions;
                    return Coisa.Position.Z + maximo.Z;
                }

                return Relevo.TentarChao(_ponto, out float chao) ? chao : _ponto.Z;
            }
        }
    }

    public partial class ModPrincipal
    {
        /// <summary>
        /// O alvo do voo de precisão, na ordem: o marcador que o bipe segue, o
        /// waypoint, o marcador mais perto. Null se o mapa não tem nenhum.
        /// Estático pras manobras, criadas junto com o mod, poderem usar.
        /// </summary>
        private static AlvoDePrecisao LerAlvoDePrecisao()
        {
            AlvoDePrecisao seguido = SeguindoMarcador() ? DoMarcador(_marcadorSeguido) : null;
            if (seguido != null)
                return seguido;

            Vector3? waypoint = LerWaypoint();
            if (waypoint != null)
                return new AlvoDePrecisao(Texto.De("waypoint"), waypoint.Value, null);

            Blip maisPerto = MarcadorSeguidoOuMaisPerto();
            return maisPerto == null ? null : DoMarcador(maisPerto);
        }

        /// <summary>Null se o marcador é do veículo em que o jogador está: guiar até ele mesmo não leva a lugar nenhum.</summary>
        private static AlvoDePrecisao DoMarcador(Blip marcador)
        {
            Entity dono = marcador.Entity;
            Entity coisa = dono != null && dono.Exists() ? dono : null;

            // O marcador de uma pessoa num carro guia até o carro: é nele que se pousa ou engata.
            if (coisa is Ped pessoa && Veiculos.AtualDe(pessoa) is Vehicle carro)
                coisa = carro;

            Vehicle meu = Veiculos.AtualDe(Game.Player.Character);
            if (coisa != null && meu != null && coisa.Handle == meu.Handle)
                return null;

            return new AlvoDePrecisao(NomeDoMarcador(marcador), Terreno.ComAlturaSeFaltar(marcador.Position), coisa);
        }
    }
}

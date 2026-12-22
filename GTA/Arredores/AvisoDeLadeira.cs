using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Fala quando o chão em que o jogador anda começa a subir ou a descer, e quando volta a ficar plano.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaLadeiraMs = 500;

        /// <summary>Uma rampa curta, de dois ou três passos, não vale a fala.</summary>
        private const int DuracaoDaLadeiraMs = 1500;

        private readonly Intervalo _medicaoDaLadeira = new Intervalo(IntervaloDaLadeiraMs);
        private readonly MudancaEstavel<Ladeira> _ladeira = new MudancaEstavel<Ladeira>(DuracaoDaLadeiraMs);

        private void TickLadeira()
        {
            if (!AvisoToca(AvisoCalavel.Ladeira, _config.Arredores.AvisarLadeira) || !_medicaoDaLadeira.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            if (!EstaAndandoNoChao(eu))
            {
                // De volta ao chão, a primeira medida só é guardada: não é uma mudança que o jogador fez andando.
                _ladeira.Esquecer();
                return;
            }

            // Parado não há rumo, e virar no lugar não muda o chão.
            Vector3 velocidade = Geometria.SemAltura(eu.Velocity);
            if (velocidade.Length() <= VelocidadeDeQuemAnda
                || !MedidorDeLadeira.TentarMedir(eu, Geometria.DirecaoNoChao(velocidade), out Ladeira ladeira))
                return;

            if (_ladeira.Mudou(ladeira, Game.GameTime))
                Fala.Pedir(MedidorDeLadeira.Descrever(ladeira));
        }
    }
}

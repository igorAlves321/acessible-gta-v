using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Com você dirigindo, avisa o veículo que vem rápido de lado ou de trás e
    /// vai bater no seu. O que vem pela frente fica com o assistente de direção.
    /// Usa o mesmo detector do aviso a pé, com regras de quem está no trânsito.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoTransitoMs = 200;

        // Rápido de verdade: uns 30 km/h, dele e da aproximação, pra fila que anda junto não contar.
        private const float VelocidadeDeQuemVemNoTransito = 8f; // m/s
        private const float AproximacaoRapida = 8f; // m/s

        // Menos tempo que a pé: no trânsito, quase tudo chega em 3 segundos e quase nada bate.
        private const float SegundosAteBaterNoTransito = 2f;
        private const float FolgaDoTransito = 0.3f;

        /// <summary>Cosseno de 45 graus: de frente até 45 graus pra cada lado é com o assistente.</summary>
        private const float FrenteDoCarro = 0.7f;

        private readonly Intervalo _buscaDoTransito = new Intervalo(IntervaloDoTransitoMs);
        private readonly DetectorDeVeiculoVindo _detectorDoTransito = new DetectorDeVeiculoVindo(
            VelocidadeDeQuemVemNoTransito, SegundosAteBaterNoTransito, FolgaDoTransito, VemDeLadoOuDeTras);

        private void TickTransito()
        {
            if (!_config.Arredores.AvisarTransito || !_buscaDoTransito.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            Vehicle meu = Veiculos.AtualDe(eu);
            if (meu == null || meu.Driver != eu || !Veiculos.EhDeRua(meu))
                return;

            Vehicle outro = _detectorDoTransito.AcharNovo(meu, Game.GameTime);
            if (outro == null)
                return;

            Geometria.LadoDoAlvo(meu, outro.Position, out float frente, out float direita);
            TocarTomDeVeiculoVindo(direita);
            Fala.Pedir(Texto.De("{0} vindo, {1}.", NomeCurto(outro), Bussola.LadoRelativo(frente, direita)),
                PrioridadeDaFala.Critica);
        }

        private static bool VemDeLadoOuDeTras(Entity meu, Vehicle outro)
        {
            Geometria.LadoDoAlvo(meu, outro.Position, out float frente, out _);
            if (frente >= FrenteDoCarro)
                return false;

            Vector3 ateMim = Geometria.DirecaoNoChao(meu.Position - outro.Position);
            Vector3 velocidade = Geometria.SemAltura(outro.Velocity - meu.Velocity);
            return Vector3.Dot(velocidade, ateMim) >= AproximacaoRapida;
        }
    }
}

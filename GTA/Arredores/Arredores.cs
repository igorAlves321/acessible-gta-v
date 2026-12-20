using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Perigos e coisas úteis pra quem anda a pé. Este arquivo tem só o ciclo;
    /// cada aviso está no seu arquivo, e aviso novo é uma linha em AvisosDosArredores.
    /// </summary>
    public partial class ModPrincipal
    {
        private ParteDoTick[] _avisosDosArredores;

        private ParteDoTick[] AvisosDosArredores => _avisosDosArredores ??= new[]
        {
            new ParteDoTick("no aviso de queda e água", TickAvisoDeChao),
            new ParteDoTick("no aviso de veículo vindo", TickVeiculoVindo),
            new ParteDoTick("no aviso de lugar fechado e escada de mão", TickAvisoDeLugar),
            new ParteDoTick("no aviso de portas e itens", TickPortasEItens),
            new ParteDoTick("no aviso de fôlego", TickDiarioDeFolego),
            new ParteDoTick("no aviso de lugares úteis", TickLugaresUteis),
            new ParteDoTick("no aviso de ladeira", TickLadeira),
            new ParteDoTick("no aviso de profundidade", TickProfundidade),
        };

        /// <summary>Chamado a cada tick pelo ModPrincipal.</summary>
        private void TickArredores()
        {
            if (!PodeUsarRadarAgora() || MenuDePausaAberto || Game.Player.Character.IsInVehicle())
            {
                PararAvisoDeChao();
                return;
            }

            foreach (ParteDoTick aviso in AvisosDosArredores)
                aviso.Rodar();
        }
    }
}

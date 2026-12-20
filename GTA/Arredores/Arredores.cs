using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Perigos e coisas úteis pra quem anda a pé, e alguns que valem também no
    /// veículo. Este arquivo tem só o ciclo; cada aviso está no seu arquivo, e
    /// aviso novo é uma linha em AvisosDosArredores ou em AvisosEmQualquerLugar.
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
            new ParteDoTick("no bipe até o item", TickBipeAteOItem),
            new ParteDoTick("no aviso de fôlego", TickDiarioDeFolego),
            new ParteDoTick("no aviso de lugares úteis", TickLugaresUteis),
            new ParteDoTick("no aviso de ladeira", TickLadeira),
            new ParteDoTick("no aviso de profundidade", TickProfundidade),
        };

        private ParteDoTick[] _avisosEmQualquerLugar;

        /// <summary>Os que valem também no veículo. Aviso novo assim é uma linha aqui.</summary>
        private ParteDoTick[] AvisosEmQualquerLugar => _avisosEmQualquerLugar ??= new[]
        {
            new ParteDoTick("no aviso de dano do veículo", TickDanoDoVeiculo),
            new ParteDoTick("no aviso da polícia", TickPolicia),
            new ParteDoTick("no aviso de trânsito", TickTransito),
        };

        /// <summary>Chamado a cada tick pelo ModPrincipal.</summary>
        private void TickArredores()
        {
            if (!PodeUsarRadarAgora() || MenuDePausaAberto)
            {
                PararAvisoDeChao();
                return;
            }

            foreach (ParteDoTick aviso in AvisosEmQualquerLugar)
                aviso.Rodar();

            if (Game.Player.Character.IsInVehicle())
            {
                PararAvisoDeChao();
                return;
            }

            foreach (ParteDoTick aviso in AvisosDosArredores)
                aviso.Rodar();
        }
    }
}

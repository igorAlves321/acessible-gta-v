using System.Windows.Forms;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Achar coisas pela vista, na tecla Ctrl+NumPad 8 a pé e nas câmeras de olhar
    /// (TeclasPorSituacao): um toque diz o que está
    /// no centro da tela, dois toques dizem o que aparece nela, segurar liga e
    /// desliga os tons de guia. Também roda o guia até o alvo (GuiaDaVista). A tecla só desce aqui; o gesto é decidido no tick,
    /// quando ela sobe, como a consulta do radar.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly GestoDeTecla _gestoDaVista = new GestoDeTecla();

        private void ApertouTeclaDaVista() => _gestoDaVista.Apertar(Relogio.Agora);

        private void TickVista()
        {
            int agora = Relogio.Agora;
            bool continuaApertada = _gestoDaVista.Apertada && Game.IsKeyPressed(TeclaDaVista());

            switch (_gestoDaVista.Atualizar(continuaApertada, agora))
            {
                case Gesto.Toque:
                    FalarCentroDaCamera();
                    break;
                case Gesto.ToqueDuplo:
                    FalarQuadroDaCamera();
                    break;
                case Gesto.Segurar:
                    AlternarTonsDaVista();
                    break;
            }

            TickGuiaDaVista(agora);
        }

        /// <summary>A tecla sozinha, sem Ctrl, Shift ou Alt, que é como o jogo informa se está apertada.</summary>
        private Keys TeclaDaVista()
        {
            Keys tecla = _teclas.TeclaDe(Acoes.OQueEstaNaVista) & Keys.KeyCode;
            if (tecla == Keys.None)
                tecla = _teclas.TeclaDe(Acoes.VistaOuSituacao) & Keys.KeyCode;
            return tecla == Keys.None ? Keys.NumPad8 : tecla;
        }
    }
}

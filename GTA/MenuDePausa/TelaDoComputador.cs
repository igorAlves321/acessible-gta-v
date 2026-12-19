using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Como a janela do jogo está agora. O settings.xml não basta: quem abre o jogo
    /// com "-windowed" joga em janela com o arquivo dizendo tela cheia.
    /// </summary>
    internal static class TelaDoComputador
    {
        private const int EstiloDaJanela = -16;       // GWL_STYLE
        private const int BarraDeTitulo = 0x00C00000; // WS_CAPTION

        private const string TelaCheia = "0";
        private const string JanelaSemBorda = "2";

        public static string Tipo()
        {
            using (Process jogo = Process.GetCurrentProcess())
            {
                IntPtr janela = jogo.MainWindowHandle;
                if (janela == IntPtr.Zero)
                    return null;
                if ((GetWindowLong(janela, EstiloDaJanela) & BarraDeTitulo) == BarraDeTitulo)
                    return Texto.De("janela");
            }

            switch (ArquivoDeGraficos.Valor("Windowed"))
            {
                case TelaCheia: return Texto.De("tela cheia");
                case JanelaSemBorda: return Texto.De("janela sem borda");
                default: return null;
            }
        }

        public static string Resolucao()
        {
            using (var largura = new OutputArgument())
            using (var altura = new OutputArgument())
            {
                Function.Call(Hash.GET_ACTUAL_SCREEN_RESOLUTION, largura, altura);
                int x = largura.GetResult<int>();
                int y = altura.GetResult<int>();
                return x > 0 && y > 0 ? Texto.De("{0} por {1}", x, y) : null;
            }
        }

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr janela, int indice);
    }
}

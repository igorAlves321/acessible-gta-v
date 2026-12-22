using System.Collections.Generic;

namespace Simulador
{
    /// <summary>
    /// Confere a cena que espera a audiodescrição: o tempo só pode andar devagar
    /// numa cena e com ninguém falando, senão a voz do personagem sairia arrastada.
    /// </summary>
    public sealed class VigiaDaVelocidade
    {
        // O mod vê a mudança no frame seguinte; o resto é folga.
        private const int FramesDeFolga = 3;

        private int _foraDaCena;
        private int _comFala;

        public int DevagarMs { get; private set; }

        public readonly HashSet<string> Problemas = new HashSet<string>();

        public void Olhar(Mundo m)
        {
            bool devagar = m.EscalaDoTempo < 1f;
            if (devagar) DevagarMs += Tempo.Frame;

            _foraDaCena = devagar && !m.Cena ? _foraDaCena + 1 : 0;
            _comFala = devagar && m.Cena && m.LegendaNaTela ? _comFala + 1 : 0;
            if (_foraDaCena > FramesDeFolga) Problemas.Add("o tempo continuou devagar fora da cena.");
            if (_comFala > FramesDeFolga) Problemas.Add("um personagem falou com a cena devagar.");
        }
    }
}

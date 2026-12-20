using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe um puxão rápido do mouse ou do analógico direito pra um lado.
    /// Com a mira presa a câmera é do mod, então esse movimento fica livre pra
    /// virar um comando. Cada puxão vale uma vez: o próximo só conta depois de
    /// o movimento parar, pra um gesto longo não trocar várias vezes.
    /// </summary>
    public sealed class PuxaoDaCamera
    {
        // O analógico vai de -1 a 1; o mouse dá o quanto andou no frame, na mesma escala.
        // Mexida pequena da mão no mouse fica bem abaixo disso.
        private const float ForcaDoPuxao = 0.6f;

        /// <summary>Abaixo disso o movimento acabou, e o próximo puxão pode contar.</summary>
        private const float Parado = 0.15f;

        private const int EntrePuxoesMs = 250;

        private readonly Control _eixo;
        private bool _armado;
        private int _ultimoEm;

        /// <param name="eixo">Pra que lado o puxão conta: o de virar (padrão) ou o de olhar pra cima e pra baixo.</param>
        public PuxaoDaCamera(Control eixo = Control.LookLeftRight)
        {
            _eixo = eixo;
        }

        /// <summary>Ignora o movimento em andamento: só conta o puxão que começar depois de parar.</summary>
        public void Desarmar() => _armado = false;

        /// <summary>-1 = puxou pra esquerda (ou pra cima), 1 = pra direita (ou pra baixo), 0 = nada. Chame todo frame.</summary>
        public int Ler(int agora)
        {
            // Com a câmera ligada o valor é o mesmo; a leitura "desligada" só garante
            // que o puxão continua sendo lido se uma cena ou missão desligar a câmera neste frame.
            float valor = Game.GetDisabledControlValueNormalized(_eixo);
            float forca = Math.Abs(valor);
            if (forca < Parado)
            {
                _armado = true;
                return 0;
            }

            if (!_armado || forca < ForcaDoPuxao || agora - _ultimoEm < EntrePuxoesMs)
                return 0;

            _armado = false;
            _ultimoEm = agora;
            return valor > 0f ? 1 : -1;
        }
    }
}

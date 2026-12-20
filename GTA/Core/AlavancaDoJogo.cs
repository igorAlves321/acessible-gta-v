using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Pra onde um analógico aponta, em oito direções, ou no centro.</summary>
    public enum DirecaoDaAlavanca
    {
        Centro,
        Cima,
        CimaDireita,
        Direita,
        BaixoDireita,
        Baixo,
        BaixoEsquerda,
        Esquerda,
        CimaEsquerda,
    }

    /// <summary>
    /// Os analógicos e os gatilhos como os scripts das missões leem (os controles de
    /// script do jogo), mesmo quando a missão desligou os controles do jogador.
    /// </summary>
    public static class AlavancaDoJogo
    {
        // Menos que meio caminho é o analógico solto ou só encostado: conta como centro.
        private const float InclinacaoMinima = 0.5f;

        // Gatilho apertado de verdade, não só encostado.
        private const float GatilhoApertado = 0.5f;

        // Oito fatias de 45 graus, a partir de "cima", no sentido do relógio.
        private const double GrausPorFatia = 45.0;

        private static readonly DirecaoDaAlavanca[] Fatias =
        {
            DirecaoDaAlavanca.Cima, DirecaoDaAlavanca.CimaDireita, DirecaoDaAlavanca.Direita, DirecaoDaAlavanca.BaixoDireita,
            DirecaoDaAlavanca.Baixo, DirecaoDaAlavanca.BaixoEsquerda, DirecaoDaAlavanca.Esquerda, DirecaoDaAlavanca.CimaEsquerda,
        };

        public static DirecaoDaAlavanca Esquerda() => Direcao(Control.ScriptLeftAxisX, Control.ScriptLeftAxisY);

        public static DirecaoDaAlavanca Direita() => Direcao(Control.ScriptRightAxisX, Control.ScriptRightAxisY);

        public static bool DoisGatilhosApertados() =>
            Valor(Control.ScriptLT) > GatilhoApertado && Valor(Control.ScriptRT) > GatilhoApertado;

        /// <summary>"cima e direita", "centro".</summary>
        public static string Nome(DirecaoDaAlavanca direcao)
        {
            switch (direcao)
            {
                case DirecaoDaAlavanca.Cima: return Texto.De("cima");
                case DirecaoDaAlavanca.CimaDireita: return Texto.De("cima e direita");
                case DirecaoDaAlavanca.Direita: return Texto.De("direita");
                case DirecaoDaAlavanca.BaixoDireita: return Texto.De("baixo e direita");
                case DirecaoDaAlavanca.Baixo: return Texto.De("baixo");
                case DirecaoDaAlavanca.BaixoEsquerda: return Texto.De("baixo e esquerda");
                case DirecaoDaAlavanca.Esquerda: return Texto.De("esquerda");
                case DirecaoDaAlavanca.CimaEsquerda: return Texto.De("cima e esquerda");
                default: return Texto.De("centro");
            }
        }

        private static DirecaoDaAlavanca Direcao(Control eixoX, Control eixoY)
        {
            float x = Valor(eixoX);

            // No jogo, o eixo de cima e baixo cresce pra baixo: pra cima é negativo.
            float cima = -Valor(eixoY);

            if (Math.Sqrt(x * x + cima * cima) < InclinacaoMinima)
                return DirecaoDaAlavanca.Centro;

            // Zero grau é pra cima e cresce no sentido do relógio, como no mostrador.
            double graus = Math.Atan2(x, cima) * 180.0 / Math.PI;
            int fatia = (int)Math.Round(graus / GrausPorFatia);
            return Fatias[Numeros.AndarEmCirculo(0, fatia, Fatias.Length)];
        }

        private static float Valor(Control controle) => Game.GetDisabledControlValueNormalized(controle);
    }
}

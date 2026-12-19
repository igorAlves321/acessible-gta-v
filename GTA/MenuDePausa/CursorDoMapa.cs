using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O lugar do mundo embaixo do cursor do mapa. GET_PAUSE_MENU_POSITION devolve
    /// sempre zero, então o mod lê onde o próprio jogo guarda. O endereço foi medido
    /// por nós, movendo o cursor e vendo o que mudava, e só vale pra versão anotada.
    /// </summary>
    internal sealed class CursorDoMapa
    {
        private const int VersaoConhecida = 3889;
        private const int LugarDoX = 0x1F77660;
        private const int TamanhoDoNumero = 4;         // bytes
        private const float PertoDoJogador = 60f;      // metros
        private const float LimiteDoMapa = 12000f;     // metros

        private const int GrupoDosMenus = 2;
        private const float Parado = 0.1f;             // folga do analógico, de 0 a 1
        private const int TempoDepoisDaTeclaMs = 400;

        private static readonly Control[] Eixos = { Control.FrontendAxisX, Control.FrontendAxisY };

        // As setas pulam de marcador em marcador; os outros são o zoom e o arrastar do mouse.
        private static readonly Control[] Botoes =
        {
            Control.FrontendUp, Control.FrontendDown, Control.FrontendLeft, Control.FrontendRight,
            Control.FrontendLt, Control.FrontendRt, Control.FrontendY, Control.FrontendAccept,
            Control.CursorAccept, Control.CursorScrollUp, Control.CursorScrollDown,
        };

        private bool _confirmado;
        private int _mexeuEm = -TempoDepoisDaTeclaMs;

        /// <summary>
        /// O jogo só move o mapa com o tempo andando. True enquanto o jogador mexe, e
        /// mais um pouco, pro cursor acabar de chegar.
        /// </summary>
        public bool Mexendo(int agora)
        {
            if (TemTeclaApertada())
                _mexeuEm = agora;

            return agora - _mexeuEm < TempoDepoisDaTeclaMs;
        }

        /// <summary>
        /// O cursor começa em cima do jogador. Se não está lá na primeira vez, o endereço
        /// não é desta cópia do jogo, e é melhor não falar nada do que um lugar errado.
        /// </summary>
        public void Conferir()
        {
            if (_confirmado || MemoriaDoJogo.Versao != VersaoConhecida)
                return;

            Vector3 lido = Ler();
            _confirmado = Geometria.Distancia2D(lido, Game.Player.Character.Position) < PertoDoJogador;
            if (!_confirmado)
                Log.Erro($"Mapa do menu: o cursor lido, {lido.X:0} {lido.Y:0}, não está perto do jogador.");
        }

        /// <summary>Null se o mod não sabe ler o cursor nesta versão do jogo.</summary>
        public Vector3? Posicao()
        {
            if (!_confirmado)
                return null;

            Vector3 lido = Ler();
            return Math.Abs(lido.X) < LimiteDoMapa && Math.Abs(lido.Y) < LimiteDoMapa ? lido : (Vector3?)null;
        }

        private static Vector3 Ler() => new Vector3(
            MemoriaDoJogo.Decimal(LugarDoX), MemoriaDoJogo.Decimal(LugarDoX + TamanhoDoNumero), 0f);

        private static bool TemTeclaApertada()
        {
            foreach (Control eixo in Eixos)
            {
                if (Math.Abs(Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, GrupoDosMenus, (int)eixo)) > Parado)
                    return true;
            }

            foreach (Control botao in Botoes)
            {
                if (Function.Call<bool>(Hash.IS_CONTROL_PRESSED, GrupoDosMenus, (int)botao)
                    || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, GrupoDosMenus, (int)botao))
                    return true;
            }

            return false;
        }
    }
}

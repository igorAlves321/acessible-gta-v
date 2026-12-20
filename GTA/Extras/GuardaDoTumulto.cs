using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Decide quando o tumulto tem que se desligar sozinho pra proteger quem
    /// joga: gente do tumulto atacando o jogador várias vezes, a vida dele caindo
    /// demais, ou o tumulto travando o jogo. Cada conferência devolve o motivo,
    /// pronto pro fim de uma frase, ou null.
    /// </summary>
    public sealed class GuardaDoTumulto
    {
        private const int AtaquesAteDesligar = 3;
        private const int JanelaDosAtaquesMs = 60000;

        /// <summary>Com a vida nessa fração ou menos, e caindo desde o começo, o tumulto sai do caminho.</summary>
        private const float VidaBaixa = 0.3f;

        /// <summary>Um frame do tumulto acima disso já se sente como engasgo.</summary>
        private const int FrameLentoMs = 50;

        private const int FramesLentosAteDesligar = 3;
        private const int JanelaDosFramesLentosMs = 30000;

        private readonly Queue<int> _ataques = new Queue<int>();
        private readonly Queue<int> _framesLentos = new Queue<int>();
        private float _vidaNoComeco;

        public void Comecar(Ped jogador)
        {
            _ataques.Clear();
            _framesLentos.Clear();
            _vidaNoComeco = Pessoas.FracaoDaVida(jogador);
        }

        /// <summary>Alguém do tumulto acabou de se virar contra o jogador.</summary>
        public string AnotarAtaque(int agora)
        {
            if (!Contar(_ataques, agora, JanelaDosAtaquesMs, AtaquesAteDesligar))
                return null;
            return Texto.De("gente do tumulto atacou você {0} vezes em um minuto", AtaquesAteDesligar);
        }

        public string ConferirVida(Ped jogador)
        {
            float vida = Pessoas.FracaoDaVida(jogador);
            if (vida > VidaBaixa || vida >= _vidaNoComeco)
                return null;
            return Texto.De("sua vida caiu pra {0}", Pessoas.Vida(jogador));
        }

        /// <param name="duracaoMs">Quanto o tumulto levou neste frame, em tempo real.</param>
        public string AnotarFrame(int duracaoMs, int agora)
        {
            if (duracaoMs <= FrameLentoMs)
                return null;

            Log.Info("Tumulto: um frame levou " + duracaoMs + " ms.");
            if (!Contar(_framesLentos, agora, JanelaDosFramesLentosMs, FramesLentosAteDesligar))
                return null;
            return Texto.De("ele estava travando o jogo");
        }

        /// <summary>Anota agora e diz se já são tantos dentro da janela.</summary>
        private static bool Contar(Queue<int> vezes, int agora, int janelaMs, int limite)
        {
            vezes.Enqueue(agora);
            while (agora - vezes.Peek() > janelaMs)
                vezes.Dequeue();
            return vezes.Count >= limite;
        }
    }
}

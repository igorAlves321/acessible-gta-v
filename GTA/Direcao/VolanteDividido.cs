using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Volante que o mod e o jogador usam ao mesmo tempo. O jogador sempre vence:
    /// assim que ele mexe, o mod para de escrever, e só volta um tempo depois de
    /// ele soltar.
    ///
    /// O controle não pode ser desabilitado: o jogo jogaria fora o valor escrito.
    /// No jogo, -1 é tudo pra esquerda e 1 é tudo pra direita.
    /// </summary>
    public sealed class VolanteDividido
    {
        private const int EsperaDepoisDoJogadorMs = 800;
        private const float ZonaMorta = 0.15f;

        /// <summary>Valor lido tão diferente do escrito só pode ter vindo do jogador.</summary>
        private const float DiferencaDoEscrito = 0.3f;

        /// <summary>O quanto a correção pode mudar por segundo, pra não dar tranco.</summary>
        private const float MudancaPorSegundo = 2f;

        private bool _escreveu;
        private int _doJogadorAte;

        /// <summary>A última correção escrita. Zero = o mod não está mexendo.</summary>
        public float Correcao { get; private set; }

        public bool JogadorComAMao { get; private set; }

        /// <summary>Chame uma vez por frame, antes de corrigir.</summary>
        public void Observar(int agora)
        {
            if (JogadorMexendo())
                _doJogadorAte = agora + EsperaDepoisDoJogadorMs;

            JogadorComAMao = agora < _doJogadorAte;
            if (JogadorComAMao || !_escreveu)
                Correcao = 0f;
            _escreveu = false;
        }

        public void Corrigir(float desejada, float segundosDoFrame)
        {
            if (JogadorComAMao)
                return;

            float passo = MudancaPorSegundo * segundosDoFrame;
            Correcao += Numeros.Limitar(desejada - Correcao, -passo, passo);
            Game.SetControlValueNormalized(Control.VehicleMoveLeftRight, Correcao);
            _escreveu = true;
        }

        /// <summary>Esquece que o jogador mexeu há pouco: só um movimento novo conta.</summary>
        public void EsquecerJogador()
        {
            _doJogadorAte = 0;
            JogadorComAMao = false;
        }

        /// <summary>
        /// "Só esquerda" e "só direita" são controles separados do que o mod
        /// escreve, então mostram a mão do jogador. A comparação com o valor
        /// escrito é a segunda checagem, pra nunca prender o volante dele.
        /// </summary>
        private bool JogadorMexendo()
        {
            if (Valor(Control.VehicleMoveLeftOnly) > ZonaMorta || Valor(Control.VehicleMoveRightOnly) > ZonaMorta)
                return true;

            float lido = Game.GetControlValueNormalized(Control.VehicleMoveLeftRight);
            float escrito = _escreveu ? Correcao : 0f;
            return Math.Abs(lido) > ZonaMorta && Math.Abs(lido - escrito) > (_escreveu ? DiferencaDoEscrito : ZonaMorta);
        }

        private static float Valor(Control controle) => Math.Abs(Game.GetControlValueNormalized(controle));
    }
}

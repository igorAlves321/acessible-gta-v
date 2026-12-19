using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Freio que o mod e o jogador usam ao mesmo tempo. Enquanto o mod escreve no
    /// freio, o jogo devolve o valor escrito, e não dá pra saber se o jogador
    /// pisou. Então o mod solta o controle por dois frames de tempos em tempos e
    /// lê de novo. Com o jogador freando, o mod não escreve nada: a freada dele
    /// vale inteira.
    /// </summary>
    public sealed class FreioDividido
    {
        private const int EscritasSeguidas = 10;
        private const int FramesLivresPraLer = 2;
        private const float ZonaMorta = 0.1f;

        private bool _escreveu;
        private int _escritas;
        private int _framesLivres;
        private float _forcaDesteFrame;

        public bool JogadorFreando { get; private set; }

        /// <summary>Chame uma vez por frame, antes de escrever.</summary>
        public void Observar()
        {
            _framesLivres = _escreveu ? 0 : _framesLivres + 1;
            _escreveu = false;
            _forcaDesteFrame = 0f;
            if (_framesLivres < FramesLivresPraLer)
                return;

            JogadorFreando = Game.GetControlValueNormalized(Control.VehicleBrake) > ZonaMorta;
            _escritas = 0;
        }

        /// <summary>Se dois limites pedem freio no mesmo frame, vale o mais forte.</summary>
        public void Frear(float forca)
        {
            bool horaDeLer = _escritas >= EscritasSeguidas && _framesLivres < FramesLivresPraLer;
            if (JogadorFreando || horaDeLer || forca <= _forcaDesteFrame)
                return;

            Game.SetControlValueNormalized(Control.VehicleBrake, forca);
            _forcaDesteFrame = forca;
            if (!_escreveu)
                _escritas++;
            _escreveu = true;
        }

        /// <summary>Esquece o que o jogador fazia antes: só uma freada nova conta.</summary>
        public void EsquecerJogador() => JogadorFreando = false;

        /// <summary>O freio de emergência escreveu direto: o próximo valor lido não é do jogador.</summary>
        public void AvisarEscritaDeFora() => _escreveu = true;
    }
}

namespace GtaAcessivel
{
    /// <summary>
    /// Toque e toque duplo decididos na hora em que a tecla desce: o primeiro toque
    /// já responde, e um segundo dentro da janela vira toque duplo. O GestoDeTecla
    /// espera a tecla subir; este não atrasa o toque simples.
    /// </summary>
    public class ToqueDuplo
    {
        // Rápido o bastante pra ser de propósito, e longo pra quem aperta devagar.
        public const int JanelaPadraoMs = 350;

        private readonly int _janelaMs;
        private bool _temToque;
        private int _ultimoToque;

        public ToqueDuplo(int janelaMs = JanelaPadraoMs)
        {
            _janelaMs = janelaMs;
        }

        /// <summary>True se este toque fecha um toque duplo. Um terceiro toque rápido conta como toque novo.</summary>
        public bool Apertou(int agora)
        {
            if (_temToque && agora - _ultimoToque <= _janelaMs)
            {
                _temToque = false;
                return true;
            }

            _temToque = true;
            _ultimoToque = agora;
            return false;
        }

        /// <summary>O próximo toque é simples, mesmo que venha logo.</summary>
        public void Esquecer() => _temToque = false;
    }
}

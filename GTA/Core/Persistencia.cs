namespace GtaAcessivel
{
    /// <summary>
    /// Só acredita numa condição depois que ela dura um tempo sem falhar, pra
    /// uma leitura solta do jogo não virar aviso.
    /// Uso: if (_fora.Durou(estaFora, Game.GameTime, 800)) ...
    /// Se parar de conferir a condição por um tempo, chame Zerar(): senão a
    /// contagem de antes vale como se ela nunca tivesse falhado.
    /// </summary>
    public sealed class Persistencia
    {
        private bool _contando;
        private int _desde;

        public bool Durou(bool condicao, int agora, int milissegundos)
        {
            if (!condicao)
            {
                _contando = false;
                return false;
            }

            if (!_contando)
            {
                _contando = true;
                _desde = agora;
            }

            return agora - _desde >= milissegundos;
        }

        public void Zerar() => _contando = false;
    }
}

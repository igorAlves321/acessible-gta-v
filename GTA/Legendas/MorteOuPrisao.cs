namespace GtaAcessivel
{
    internal enum FimDoJogador
    {
        Nenhum,
        Morto,
        Preso,
    }

    /// <summary>
    /// Percebe a hora em que o jogador morre ou é preso, uma vez cada. A próxima
    /// só conta depois que ele volta vivo e solto por um tempo: a prisão e a morte
    /// passam por várias etapas, e cada uma não pode virar um aviso.
    /// </summary>
    internal sealed class MorteOuPrisao
    {
        private const int VoltaDoJogadorMs = 2000;

        private readonly Persistencia _livre = new Persistencia();
        private bool _avisou;

        public FimDoJogador Atualizar(bool morto, bool preso, int agora)
        {
            if (_avisou)
            {
                if (_livre.Durou(!morto && !preso, agora, VoltaDoJogadorMs))
                    _avisou = false;
                return FimDoJogador.Nenhum;
            }

            if (!morto && !preso)
                return FimDoJogador.Nenhum;

            _avisou = true;
            _livre.Zerar();
            return morto ? FimDoJogador.Morto : FimDoJogador.Preso;
        }
    }
}

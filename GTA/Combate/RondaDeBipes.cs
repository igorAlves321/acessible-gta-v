namespace GtaAcessivel
{
    /// <summary>
    /// De quem é a vez de bipar: um inimigo de cada vez, do mais perto pro mais
    /// longe, e uma pausa antes de recomeçar, que deixa espaço pro radar.
    /// </summary>
    public sealed class RondaDeBipes
    {
        private const int EntreInimigosMs = 350;
        private const int PausaEntreRondasMs = 1500;
        private const int MaximoDeInimigos = 4;

        private int _indice;
        private int _proximoEm;

        /// <summary>Há quanto tempo o próximo bipe já podia ter tocado. Negativo = ainda não é hora.</summary>
        public int AtrasoMs(int agora) => agora - _proximoEm;

        /// <summary>Índice do inimigo que bipa agora. Só chame com pelo menos um inimigo.</summary>
        public int Proximo(int total, int agora)
        {
            int naRonda = Numeros.Limitar(total, 1, MaximoDeInimigos);
            int vez = _indice < naRonda ? _indice : 0;

            bool ultimo = vez == naRonda - 1;
            _indice = ultimo ? 0 : vez + 1;
            _proximoEm = agora + (ultimo ? PausaEntreRondasMs : EntreInimigosMs);
            return vez;
        }
    }
}

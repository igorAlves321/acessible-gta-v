namespace GtaAcessivel
{
    /// <summary>
    /// Um aviso de fundo que não pode se perder. A fala de ambiente só sai com o
    /// leitor quieto e, se não sair, é descartada; aqui ela é pedida de novo a cada
    /// tentativa até sair, até ser trocada por uma mais nova ou até ficar velha.
    /// A validade só corre com o leitor quieto: uma fala longa não faz o aviso sumir.
    /// </summary>
    internal sealed class AvisoDeFundo
    {
        private readonly int _validadeMs;
        private string _texto;
        private int _desde;

        /// <param name="validadeMs">Depois disso sem conseguir falar, o aviso já não diz nada de útil e é largado.</param>
        public AvisoDeFundo(int validadeMs)
        {
            _validadeMs = validadeMs;
        }

        /// <summary>Põe um aviso novo no lugar do que ainda não saiu.</summary>
        public void Trocar(string texto, int agora)
        {
            _texto = texto;
            _desde = agora;
        }

        /// <summary>Pede a fala do aviso guardado, se houver. Chame a cada checagem do tick.</summary>
        public void Tentar(int agora)
        {
            if (_texto == null)
                return;

            if (Fala.Ocupada)
            {
                _desde = agora;
                return;
            }

            if (agora - _desde > _validadeMs)
            {
                _texto = null;
                return;
            }

            string texto = _texto;
            Fala.Pedir(texto, PrioridadeDaFala.Ambiente, () =>
            {
                if (_texto == texto)
                    _texto = null;
            });
        }

        public void Largar() => _texto = null;
    }
}

using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Quanto ar sobra nadando debaixo d'água. O jogo dá um número sem unidade
    /// conhecida (veja DiarioDeFolego), então o mod fala em fração do ar que tinha
    /// ao afundar: metade, um quarto, acabando. Com equipamento de mergulho o número
    /// não cai, e aí nada é falado.
    /// </summary>
    internal sealed class ArDoMergulho
    {
        // Avisos em fração do ar ao afundar, do maior pro menor.
        private static readonly float[] Faixas = { 0.5f, 0.25f, 0.1f };

        /// <summary>Menos que isso de queda é ruído da leitura, não ar acabando.</summary>
        private const float QuedaMinima = 0.02f;

        private float _inicial = -1f;
        private int _faixaAvisada = -1;

        public bool Medindo => _inicial > 0f;

        public void Reiniciar()
        {
            _inicial = -1f;
            _faixaAvisada = -1;
        }

        /// <summary>Fração de 0 a 1 do ar de quando afundou, ou -1 se não dá pra saber ou não cai.</summary>
        public float Fracao()
        {
            float agora = Game.Player.RemainingUnderwaterTime;
            if (_inicial <= 0f || agora < 0f || _inicial - agora < _inicial * QuedaMinima)
                return -1f;
            return Numeros.Limitar01(agora / _inicial);
        }

        /// <summary>Chamado com o jogador debaixo d'água. Devolve o aviso de uma faixa nova, ou null.</summary>
        public string Atualizar()
        {
            float agora = Game.Player.RemainingUnderwaterTime;
            if (_inicial <= 0f)
            {
                _inicial = agora;
                return null;
            }

            float fracao = Fracao();
            if (fracao < 0f)
                return null;

            int faixa = -1;
            for (int i = 0; i < Faixas.Length; i++)
                if (fracao <= Faixas[i])
                    faixa = i;
            if (faixa <= _faixaAvisada)
                return null;

            _faixaAvisada = faixa;
            return Aviso(faixa);
        }

        /// <summary>Pra fala na hora: "Metade do ar".</summary>
        public string Descrever()
        {
            float fracao = Fracao();
            if (fracao < 0f)
                return null;
            return Texto.De("{0} do ar", Numeros.Porcentagem(fracao, 1f));
        }

        private static string Aviso(int faixa)
        {
            switch (faixa)
            {
                case 0: return Texto.De("Metade do ar.");
                case 1: return Texto.De("Um quarto do ar. Pense em subir.");
                default: return Texto.De("Ar acabando. Suba agora.");
            }
        }

        /// <summary>O último aviso é perigo de morrer afogado.</summary>
        public bool Critico => _faixaAvisada == Faixas.Length - 1;
    }
}

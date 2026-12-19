using System;

namespace GtaAcessivel
{
    /// <summary>
    /// A conta de encostar: primeiro o carro reduz na própria faixa, e só então
    /// começam a contar os metros e o tempo até parar na beira. Assim a distância
    /// vale pra velocidade em que ele vai mesmo andar, venha a 20 ou a 160 km/h.
    /// Não conhece o jogo: recebe medidas e diz a que velocidade andar.
    /// </summary>
    public sealed class ParadaNaBeira
    {
        /// <summary>A esta distância da beira, em metros, já conta como encostado.</summary>
        public const float Encostado = 1f;

        // Velocidades em m/s, freada em m/s², distâncias em metros, tempos em segundos.
        private const float VelocidadeDeEncostar = 10f;
        private const float FolgaDaVelocidade = 1f;
        private const float Freada = 2f;

        /// <summary>Metros pra passar da faixa pra beira antes de começar a parar.</summary>
        private const float MetrosPraMudarDeLado = 15f;

        /// <summary>Chegando ainda longe da beira, anda mais um pouco pra terminar de entrar.</summary>
        private const float PassoExtra = 8f;
        private const float MaximoDePassosExtras = 40f;

        /// <summary>Não para em cima do cruzamento: passa dele e anda mais isso.</summary>
        private const float DepoisDoCruzamento = 25f;
        private const float AntesDoFimDaRua = 10f;

        /// <summary>
        /// Abaixo disso o mod acelera de leve. Mais devagar, os metros que faltam
        /// depois de um cruzamento não caberiam no tempo.
        /// </summary>
        private const float VelocidadeParaManter = 6f;

        private const float TempoPraReduzir = 30f;
        private const float TempoPraParar = 30f;

        private float _segundos;
        private float _metrosExtras;

        /// <summary>Ainda rápido demais pra ir pro lado: reduz sem sair da faixa.</summary>
        public bool Reduzindo { get; private set; }

        /// <summary>Metros de rua até parar. Só diminui depois de reduzir.</summary>
        public float Falta { get; private set; }

        public bool Demorou => _segundos > (Reduzindo ? TempoPraReduzir : TempoPraParar);

        public float VelocidadeAlvo => Reduzindo
            ? VelocidadeDeEncostar
            : Math.Min(VelocidadeDeEncostar, (float)Math.Sqrt(2f * Freada * Falta));

        /// <summary>Precisa de um pouco de acelerador pra chegar na beira.</summary>
        public bool PrecisaAcelerar(float velocidade)
        {
            return !Reduzindo && velocidade < Math.Min(VelocidadeAlvo - FolgaDaVelocidade, VelocidadeParaManter);
        }

        public void Comecar(float velocidade)
        {
            _segundos = 0f;
            _metrosExtras = 0f;
            Reduzindo = velocidade > VelocidadeDeEncostar + FolgaDaVelocidade;
            Falta = MetrosPraMudarDeLado + VelocidadeDeEncostar * VelocidadeDeEncostar / (2f * Freada);
        }

        /// <param name="faltaDeLado">Metros até a beira. Positivo = ainda tem que ir pra direita.</param>
        public void Andar(float velocidade, float segundos, float faltaDeLado)
        {
            _segundos += segundos;
            if (Reduzindo)
            {
                if (velocidade > VelocidadeDeEncostar + FolgaDaVelocidade)
                    return;

                Reduzindo = false;
                _segundos = 0f;
            }

            float andou = velocidade * segundos;
            Falta = Math.Max(0f, Falta - andou);
            if (Falta < PassoExtra && faltaDeLado > Encostado && _metrosExtras < MaximoDePassosExtras)
            {
                Falta = PassoExtra;
                _metrosExtras += andou;
            }
        }

        public void PassarDoCruzamento(float metrosAteEle)
        {
            if (metrosAteEle < Falta + PassoExtra)
                Falta = Math.Max(Falta, metrosAteEle + DepoisDoCruzamento);
        }

        /// <summary>A rua acaba antes: melhor parar cedo do que sair dela.</summary>
        public void PararAntesDoFim(float metrosAteOFim)
        {
            Falta = Math.Min(Falta, Math.Max(0f, metrosAteOFim - AntesDoFimDaRua));
        }
    }
}

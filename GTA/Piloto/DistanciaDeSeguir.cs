namespace GtaAcessivel
{
    /// <summary>
    /// A distância que o "seguir de longe" mantém do alvo, e os avisos quando ela
    /// sai da faixa: perto demais assusta o alvo na missão, longe demais perde ele.
    /// </summary>
    internal sealed class DistanciaDeSeguir
    {
        // Faixa em fração da distância pedida. Dentro dela está bom; fora, avisa.
        private const float FracaoPertoDemais = 0.6f;
        private const float FracaoLongeDemais = 1.6f;
        private const float FracaoDeVoltaMin = 0.8f;
        private const float FracaoDeVoltaMax = 1.25f;

        /// <summary>A leitura pisca na curva e no sinal: só acredita na faixa nova depois disso.</summary>
        private const int DuracaoPraAvisarMs = 1500;

        private readonly float _minimaM;
        private readonly float _maximaM;
        private readonly float _passoM;
        private readonly Persistencia _mudouDeFaixa = new Persistencia();
        private Faixa _faixaAvisada = Faixa.Boa;

        private enum Faixa { Boa, PertoDemais, LongeDemais }

        public DistanciaDeSeguir(float minimaM, float inicialM, float maximaM, float passoM)
        {
            _minimaM = minimaM;
            _maximaM = maximaM;
            _passoM = passoM;
            DesejadaM = inicialM;
        }

        /// <summary>Continua valendo na próxima vez.</summary>
        public float DesejadaM { get; private set; }

        public bool PertoDemais(float distancia) => distancia < DesejadaM * FracaoPertoDemais;

        public bool LongeDemais(float distancia) => distancia > DesejadaM * FracaoLongeDemais;

        public void Reiniciar()
        {
            _mudouDeFaixa.Zerar();
            _faixaAvisada = Faixa.Boa;
        }

        /// <param name="sentido">1 pra mais perto, -1 pra mais longe (seta direita e esquerda, como "mais rápido").</param>
        public void Mudar(int sentido)
        {
            float nova = Numeros.Limitar(DesejadaM - sentido * _passoM, _minimaM, _maximaM);
            if (nova == DesejadaM)
            {
                Fala.Pedir(sentido > 0 ? Texto.De("Distância mínima.") : Texto.De("Distância máxima."));
                return;
            }

            DesejadaM = nova;
            Reiniciar();
            Fala.Pedir(Texto.De("Seguindo a {0}.", TextoDeDistancia.Metros(nova)));
        }

        /// <summary>O aviso de faixa nova, pronto pra falar, ou null.</summary>
        public string Avisar(float distancia, int agora)
        {
            Faixa agoraEsta = FaixaDe(distancia);
            if (agoraEsta == _faixaAvisada || !_mudouDeFaixa.Durou(true, agora, DuracaoPraAvisarMs))
            {
                if (agoraEsta == _faixaAvisada)
                    _mudouDeFaixa.Zerar();
                return null;
            }

            _mudouDeFaixa.Zerar();
            _faixaAvisada = agoraEsta;
            string metros = TextoDeDistancia.Metros(distancia);
            switch (agoraEsta)
            {
                case Faixa.PertoDemais: return Texto.De("Perto demais, {0}. Freando.", metros);
                case Faixa.LongeDemais: return Texto.De("Ficando pra trás, {0}. Acelerando.", metros);
                default: return Texto.De("Na distância de novo, {0}.", metros);
            }
        }

        /// <summary>Pra voltar à faixa boa, tem que entrar bem nela: na beirada, o aviso iria e voltaria.</summary>
        private Faixa FaixaDe(float distancia)
        {
            if (PertoDemais(distancia))
                return Faixa.PertoDemais;
            if (LongeDemais(distancia))
                return Faixa.LongeDemais;

            bool bemDentro = distancia >= DesejadaM * FracaoDeVoltaMin && distancia <= DesejadaM * FracaoDeVoltaMax;
            return bemDentro ? Faixa.Boa : _faixaAvisada;
        }
    }
}

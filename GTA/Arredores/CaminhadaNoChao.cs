using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    internal enum EstadoDaCaminhada
    {
        Parada,
        Andando,

        /// <summary>Chegou ao fim do alcance, ou a uma parede, sem perigo.</summary>
        SemPerigo,

        AchouPerigo,

        /// <summary>O jogo não respondeu a uma sonda: não dá pra dizer nada sobre o chão.</summary>
        SemResposta,
    }

    /// <summary>
    /// "Anda" à frente do jogador com sondas, um passo por vez, acompanhando o
    /// relevo. Em cada passo uma sonda vê se dá pra passar e outra, de cima pra
    /// baixo, acha o chão. Como cada passo parte do chão do anterior, escada,
    /// rampa e meio-fio são só diferenças pequenas entre passos, e o que está
    /// atrás de parede ou grade não conta.
    ///
    /// Uso: Comecar(), e depois Continuar() em todo tick. O jogo joga fora o
    /// pedido de sonda que não é conferido a cada frame.
    /// </summary>
    internal sealed class CaminhadaNoChao
    {
        private const float Passo = 0.75f;
        private const float FundoDaSonda = 12f;

        // Grossa o bastante pra vão entre tábuas e grade de bueiro não virar buraco.
        private const float RaioDaSondaDeChao = 0.25f;
        private const float AlturaDaSondaDeChao = 1f;

        // Pega muro e corrimão (de 70 cm a 1,10 m), mas deixa passar escada que sobe.
        private const float AlturaDaPassagem = 0.9f;
        private const float RaioDaPassagem = 0.2f;

        /// <summary>Subida maior que isso num passo só é mureta ou caixote: o jogador para ali.</summary>
        private const float SubidaQueBloqueia = 0.7f;

        /// <summary>Descer isso em dois passos dá mais de 50 graus: nem escada nem rampa.</summary>
        private const float DescidaDeBarranco = 2f;

        /// <summary>Perto dessa profundidade o personagem já começa a nadar.</summary>
        private const float ProfundidadeQueImporta = 1f;

        /// <summary>Superfície mais alta que isso em relação aos pés é mar por cima de túnel, não água à frente.</summary>
        private const float AguaAcimaDosPes = 1f;

        /// <summary>O ponto central da pessoa em pé fica uns 1 metro acima dos pés.</summary>
        private const float DoCentroAosPes = 1f;

        private static readonly Vector3 PraBaixo = new Vector3(0f, 0f, -1f);

        private readonly Sonda _passagem = new Sonda();
        private readonly Sonda _chao = new Sonda();

        private Ped _quem;
        private Vector3 _direcao;
        private Vector3 _aqui;          // último ponto de chão conhecido
        private float _alturaAnterior;  // chão de um passo antes de _aqui
        private float _alturaDosPes;
        private float _andado;
        private float _alcance;
        private float _quedaMinima;

        public EstadoDaCaminhada Estado { get; private set; }

        /// <summary>Só vale com o estado AchouPerigo.</summary>
        public PerigoNoChao Perigo { get; private set; }

        public void Comecar(Ped quem, Vector3 direcao, float alcance, float quedaMinima)
        {
            Vector3 centro = quem.Position;
            _quem = quem;
            _direcao = direcao;
            _alcance = alcance;
            _quedaMinima = quedaMinima;
            _alturaDosPes = centro.Z - DoCentroAosPes;
            _alturaAnterior = _alturaDosPes;
            _aqui = new Vector3(centro.X, centro.Y, _alturaDosPes);
            _andado = 0f;
            Estado = EstadoDaCaminhada.Andando;
            LancarPasso();
        }

        public void Parar()
        {
            _passagem.Zerar();
            _chao.Zerar();
            Estado = EstadoDaCaminhada.Parada;
        }

        public void Continuar()
        {
            if (Estado != EstadoDaCaminhada.Andando)
                return;

            _passagem.Recolher();
            _chao.Recolher();
            if (!_passagem.Aguardando && !_chao.Aguardando)
                AvaliarPasso();
        }

        private void LancarPasso()
        {
            const IntersectFlags camadas = Sonda.CamadasDeParede;

            _passagem.Zerar();
            _passagem.Lancar(Acima(_aqui, AlturaDaPassagem), _direcao, Passo, RaioDaPassagem, camadas, _quem);

            _chao.Zerar();
            _chao.Lancar(Acima(_aqui + _direcao * Passo, AlturaDaSondaDeChao), PraBaixo,
                AlturaDaSondaDeChao + FundoDaSonda, RaioDaSondaDeChao, camadas, _quem);
        }

        private void AvaliarPasso()
        {
            if (!Respondeu(_passagem) || !Respondeu(_chao))
            {
                Estado = EstadoDaCaminhada.SemResposta;
                return;
            }

            if (!_passagem.NaoBateu)
            {
                Estado = EstadoDaCaminhada.SemPerigo; // parede ou grade: o jogador não passa daqui
                return;
            }

            bool temChao = !_chao.NaoBateu;
            Vector3 proximo = _aqui + _direcao * Passo;
            proximo.Z = temChao ? _chao.PontoDaBatida.Z : _aqui.Z - FundoDaSonda;

            if (AcharPerigo(proximo, temChao, out PerigoNoChao perigo))
            {
                Perigo = perigo;
                Estado = EstadoDaCaminhada.AchouPerigo;
                return;
            }

            SeguirPara(proximo);
        }

        private void SeguirPara(Vector3 proximo)
        {
            bool bloqueado = proximo.Z - _aqui.Z > SubidaQueBloqueia;
            _alturaAnterior = _aqui.Z;
            _aqui = proximo;
            _andado += Passo;

            if (bloqueado || _andado >= _alcance)
                Estado = EstadoDaCaminhada.SemPerigo;
            else
                LancarPasso();
        }

        private bool AcharPerigo(Vector3 proximo, bool temChao, out PerigoNoChao perigo)
        {
            perigo = new PerigoNoChao { Ponto = new Vector3(proximo.X, proximo.Y, _aqui.Z) };

            if (TemAguaFunda(proximo, temChao, out float superficie))
            {
                perigo.Tipo = TipoDePerigo.Agua;
                perigo.Altura = _aqui.Z - superficie;
                return true;
            }

            float descida = _aqui.Z - proximo.Z;
            if (!temChao || descida >= _quedaMinima)
            {
                perigo.Tipo = TipoDePerigo.Queda;
                perigo.Altura = descida;
                perigo.SemFundo = !temChao;
                return true;
            }

            if (_alturaAnterior - proximo.Z >= Math.Max(DescidaDeBarranco, _quedaMinima))
            {
                perigo.Tipo = TipoDePerigo.Barranco;
                return true;
            }

            return false;
        }

        private bool TemAguaFunda(Vector3 ponto, bool temChao, out float superficie)
        {
            // O native não conhece todo rio raso: nesse caso ele diz que não tem
            // água, ou dá uma altura muito negativa, que a conta abaixo descarta.
            var saida = new OutputArgument();
            bool temAgua = Function.Call<bool>(Hash.GET_WATER_HEIGHT,
                ponto.X, ponto.Y, _aqui.Z + AlturaDaSondaDeChao, saida);
            superficie = temAgua ? saida.GetResult<float>() : 0f;
            if (!temAgua || superficie > _alturaDosPes + AguaAcimaDosPes)
                return false;

            // Sem chão, ponto.Z é o fim da sonda: água abaixo dele também não conta.
            float profundidade = superficie - ponto.Z;
            return profundidade >= (temChao ? ProfundidadeQueImporta : 0f);
        }

        /// <summary>O jogo disse "bateu aqui" ou "não bateu em nada". Fora isso, não sabemos.</summary>
        private static bool Respondeu(Sonda sonda) => sonda.NaoBateu || sonda.Distancia >= 0f;

        private static Vector3 Acima(Vector3 ponto, float metros) => new Vector3(ponto.X, ponto.Y, ponto.Z + metros);
    }
}

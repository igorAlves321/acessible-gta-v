using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Manobra de helicóptero: vai até o alvo e fica parado no ar em cima dele, a
    /// uma altura escolhida acima do teto do alvo (ou do chão). Serve pra descer de
    /// rapel, pairar sobre um buraco, ou se posicionar antes de engatar. Se o alvo
    /// anda, vai junto. Setas pra cima e pra baixo mudam a altura; esquerda e
    /// direita, a velocidade até lá. Só termina quando o jogador cancela.
    /// </summary>
    internal sealed class PairarNoPonto : JeitoDeVeiculo
    {
        private const int PassoDeAltura = 2;
        private const int AlturaMinima = 2;
        private const int AlturaMaxima = 150;

        /// <summary>A tarefa considera que chegou a esta distância do ponto.</summary>
        private const float RaioDaTarefa = 1f;

        /// <summary>Quanto o helicóptero pode descer perto do chão no caminho, além do ponto.</summary>
        private const int FolgaDoChaoNoCaminho = 2;

        // "Em cima" com uma folga que o vento e a tarefa do jogo permitem.
        private const float EmCimaNoChao = 2.5f;
        private const float EmCimaNaAltura = 2.5f;
        private const float SaiuDeCima = 8f;

        /// <summary>O ponto mudou isso desde o último pedido (o alvo andou, a altura mudou): pede de novo.</summary>
        private const float AlvoAndou = 3f;
        private const float AlturaMudou = 1f;

        // -1 deixa o jogo escolher.
        private const float SemDirecaoFinal = -1f;
        private const float FreadaPadraoDoJogo = -1f;

        private readonly Func<AlvoDePrecisao> _lerAlvo;
        private readonly Func<ConfiguracaoDoVooDePrecisao> _config;

        private AlvoDePrecisao _alvo;
        private Vector3 _pontoFixo;
        private Vector3 _ultimoPedido;
        private bool _emCima;

        public PairarNoPonto(Func<AlvoDePrecisao> lerAlvo, Func<ConfiguracaoDoVooDePrecisao> config)
            : base(minimaKmh: 10, inicialKmh: 40, maximaKmh: 120)
        {
            _lerAlvo = lerAlvo;
            _config = config;
        }

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool TemAltitude => true;

        public override bool EstaNoAr => Veiculo != null && Veiculo.Exists() && Veiculo.IsInAir;

        protected override string AvisoDeQuebra => Texto.De("O helicóptero quebrou.");

        private int Altura => Numeros.Limitar(_config().AlturaDoPairar, AlturaMinima, AlturaMaxima);

        public override bool Serve(Vehicle veiculo) => false;

        public override string RecusaParaLigar() =>
            Veiculo.Type == VehicleType.Helicopter ? null : Texto.De("Pairar só funciona de helicóptero.");

        public override void Partir(Vector3? destino)
        {
            _alvo = _lerAlvo();
            _pontoFixo = Veiculo.Position;
            _emCima = false;
            Mandar();

            string altura = TextoDeDistancia.Metros(Altura);
            Fala.Pedir(_alvo == null
                ? Texto.De("Sem alvo. Pairando aqui, a {0} do chão.", altura)
                : Texto.De("Indo pairar a {0} acima de {1}. {2}.", altura, _alvo.Nome, AteLa(_alvo.Posicao)));
        }

        public override void IrPara(Vector3 destino) => Mandar();

        public override FimDoPiloto Conferir()
        {
            if (_alvo != null && !_alvo.Existe)
            {
                _alvo = null;
                _pontoFixo = Veiculo.Position;
                _emCima = false;
                Mandar();
                Fala.Pedir(Texto.De("O alvo sumiu. Pairando aqui."));
                return null;
            }

            Vector3 meta = Meta();
            if (Geometria.Distancia2D(meta, _ultimoPedido) > AlvoAndou || Math.Abs(meta.Z - _ultimoPedido.Z) > AlturaMudou)
                Mandar();

            AvisarSeChegouOuSaiu(meta);
            return null;
        }

        public override void MudarAltitude(int sentido)
        {
            int nova = Numeros.Limitar(Altura + sentido * PassoDeAltura, AlturaMinima, AlturaMaxima);
            if (nova == Altura)
            {
                Fala.Pedir(sentido > 0 ? Texto.De("Altura máxima.") : Texto.De("Altura mínima."));
                return;
            }

            _config().AlturaDoPairar = nova;
            Configuracao.Atual.Salvar();
            _emCima = false;
            Mandar();
            Fala.Pedir(Texto.De("Pairando a {0}.", TextoDeDistancia.Metros(nova)));
        }

        protected override void AplicarVelocidade() => Mandar();

        private void AvisarSeChegouOuSaiu(Vector3 meta)
        {
            float noChao = Geometria.Distancia2D(Veiculo.Position, meta);
            float naAltura = Math.Abs(Veiculo.Position.Z - meta.Z);

            if (!_emCima && noChao <= EmCimaNoChao && naAltura <= EmCimaNaAltura)
            {
                _emCima = true;
                Fala.Pedir(_alvo == null
                    ? Texto.De("Parado no ar.")
                    : Texto.De("Em cima de {0}.", _alvo.Nome), PrioridadeDaFala.Critica);
            }
            else if (_emCima && noChao > SaiuDeCima)
            {
                _emCima = false;
                Fala.Pedir(Texto.De("Saiu de cima. Voltando."));
            }
        }

        /// <summary>Onde o centro do helicóptero deve ficar: a altura conta da barriga dele.</summary>
        private Vector3 Meta()
        {
            var (minimo, _) = Veiculo.Model.Dimensions;
            Vector3 ponto = _alvo != null ? _alvo.Posicao : _pontoFixo;
            float topo = _alvo != null ? _alvo.Topo : ChaoDebaixo(_pontoFixo);
            return new Vector3(ponto.X, ponto.Y, topo + Altura - minimo.Z);
        }

        private float ChaoDebaixo(Vector3 ponto)
        {
            return Relevo.TentarChao(ponto, out float chao) ? chao : Veiculo.Position.Z - Veiculo.HeightAboveGround;
        }

        private void Mandar()
        {
            Vector3 meta = Meta();
            _ultimoPedido = meta;
            Missao = VehicleMissionType.GoTo;
            Jogador.Task.StartHeliMission(Veiculo, meta, Missao, VelocidadeMs, RaioDaTarefa, (int)Math.Ceiling(meta.Z),
                FolgaDoChaoNoCaminho, SemDirecaoFinal, FreadaPadraoDoJogo, HeliMissionFlags.StartEngineImmediately);
        }
    }
}

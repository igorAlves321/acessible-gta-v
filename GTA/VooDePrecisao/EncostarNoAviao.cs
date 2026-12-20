using System;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Manobra de avião: o jogo persegue um avião que está voando, ficando atrás
    /// dele, e o mod encurta a distância em etapas (120, 60, 30 e 12 metros da
    /// traseira) só quando está alinhado, até entrar pela traseira, como na rampa
    /// do avião de carga. A velocidade é a do avião alvo. O alvo é o avião do
    /// marcador seguido ou, sem ele, o avião voando mais perto.
    /// </summary>
    internal sealed class EncostarNoAviao : JeitoDeVeiculo
    {
        private const string TarefaDePerseguir = "SCRIPT_TASK_PLANE_CHASE";
        private const float RaioDaBusca = 2000f;

        /// <summary>Metros atrás da traseira do alvo em cada etapa. Depois da última, entra.</summary>
        private static readonly float[] DistanciasAtras = { 120f, 60f, 30f, 12f };

        // Alinhado com a posição da etapa, por um tempo, pra passar pra próxima.
        private const float FolgaNoLado = 4f;
        private const float FolgaNaAltura = 4f;
        private const float FolgaNaDistancia = 8f;
        private const int AlinhadoPorMs = 3000;
        private const int AvisarDemoraDepoisDeMs = 40000;

        /// <summary>Entrando: quanto da cabine fica pra dentro da traseira do alvo, em fração do comprimento dele.</summary>
        private const float FundoDaEntrada = 0.3f;

        /// <summary>Folga das paredes do alvo pra contar que entrou.</summary>
        private const float FolgaDasParedes = 1f;

        private readonly Func<AlvoDePrecisao> _lerAlvo;

        private Vehicle _alvo;
        private string _nome;
        private int _etapa;
        private int _etapaDesde;
        private int _alinhadoDesde;
        private bool _avisouDemora;

        public EncostarNoAviao(Func<AlvoDePrecisao> lerAlvo) : base(minimaKmh: 100, inicialKmh: 200, maximaKmh: 400)
        {
            _lerAlvo = lerAlvo;
        }

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool EstaNoAr => Veiculo != null && Veiculo.Exists() && Veiculo.IsInAir;

        protected override string AvisoDeQuebra => Texto.De("O avião quebrou.");

        public override bool Serve(Vehicle veiculo) => false;

        /// <summary>Também escolhe o avião alvo.</summary>
        public override string RecusaParaLigar()
        {
            if (Veiculo.Type != VehicleType.Plane)
                return Texto.De("Encostar no avião só funciona de avião.");
            if (!Veiculo.IsInAir)
                return Texto.De("Decole primeiro.");

            _alvo = EscolherAlvo();
            return _alvo == null
                ? Texto.De("Nenhum avião voando por perto. Siga com o bipe o marcador do avião.")
                : null;
        }

        public override void Partir(Vector3? destino)
        {
            _nome = Veiculos.Nome(_alvo);
            _etapa = 0;
            _avisouDemora = false;
            Perseguir();
            Fala.Pedir(Texto.De("Indo pra trás de {0}. {1}.", _nome, AteLa(_alvo.Position)));
        }

        public override void IrPara(Vector3 destino)
        {
        }

        public override FimDoPiloto Conferir()
        {
            if (!_alvo.Exists() || _alvo.IsDead)
                return new FimDoPiloto(Texto.De("O avião alvo sumiu. Você está no controle."));

            Vector3 eu = _alvo.GetPositionOffset(Veiculo.Position);
            if (Dentro(eu))
                return new FimDoPiloto(Texto.De("Dentro de {0}. Você está no controle.", _nome));

            if (!Alinhado(eu - PosicaoDaEtapa()))
            {
                _alinhadoDesde = 0;
                AvisarSeDemora();
                return null;
            }

            int agora = Game.GameTime;
            if (_alinhadoDesde == 0)
                _alinhadoDesde = agora;
            else if (agora - _alinhadoDesde >= AlinhadoPorMs && _etapa < DistanciasAtras.Length)
                Avancar();

            return null;
        }

        public override void MudarVelocidade(int sentido) =>
            Fala.Pedir(Texto.De("A velocidade segue a do avião alvo."));

        protected override void AplicarVelocidade()
        {
        }

        public override bool TarefaAindaEhMinha() =>
            Jogador != null && Jogador.Exists() && TarefaDoJogo.EstaAtiva(Jogador, TarefaDePerseguir);

        private Vehicle EscolherAlvo()
        {
            AlvoDePrecisao alvo = _lerAlvo();
            if (alvo?.Coisa is Vehicle marcado && EhAviaoVoando(marcado))
                return marcado;

            Vector3 aqui = Veiculo.Position;
            return World.GetNearbyVehicles(aqui, RaioDaBusca)
                .Where(EhAviaoVoando)
                .OrderBy(v => v.Position.DistanceTo(aqui))
                .FirstOrDefault();
        }

        private bool EhAviaoVoando(Vehicle veiculo) =>
            veiculo.Exists() && !veiculo.IsDead && veiculo.Handle != Veiculo.Handle
            && veiculo.Type == VehicleType.Plane && veiculo.IsInAir;

        private void Avancar()
        {
            _etapa++;
            _etapaDesde = Game.GameTime;
            _alinhadoDesde = 0;
            _avisouDemora = false;
            Perseguir();
            Fala.Pedir(_etapa < DistanciasAtras.Length
                ? Texto.De("{0} atrás de {1}.", TextoDeDistancia.Metros(DistanciasAtras[_etapa]), _nome)
                : Texto.De("Alinhado. Entrando em {0}.", _nome), PrioridadeDaFala.Critica);
        }

        private void AvisarSeDemora()
        {
            if (_avisouDemora || Game.GameTime - _etapaDesde < AvisarDemoraDepoisDeMs)
                return;

            _avisouDemora = true;
            Fala.Pedir(Texto.De("Está difícil alinhar com {0}. Continuo atrás dele.", _nome));
        }

        /// <summary>Onde o avião do jogador deve ficar, nas medidas do alvo: X pra direita, Y pra frente, Z pra cima.</summary>
        private Vector3 PosicaoDaEtapa()
        {
            var (minimo, _) = _alvo.Model.Dimensions;
            if (_etapa < DistanciasAtras.Length)
                return new Vector3(0f, minimo.Y - DistanciasAtras[_etapa], 0f);

            // Dentro, no chão do porão: a barriga do avião do jogador logo acima do fundo do alvo.
            var (meuMinimo, _) = Veiculo.Model.Dimensions;
            return new Vector3(0f, minimo.Y * FundoDaEntrada, minimo.Z - meuMinimo.Z + FolgaDasParedes);
        }

        private bool Alinhado(Vector3 erro) =>
            Math.Abs(erro.X) <= FolgaNoLado && Math.Abs(erro.Z) <= FolgaNaAltura && Math.Abs(erro.Y) <= FolgaNaDistancia;

        private bool Dentro(Vector3 eu)
        {
            var (minimo, maximo) = _alvo.Model.Dimensions;
            return eu.X > minimo.X + FolgaDasParedes && eu.X < maximo.X - FolgaDasParedes
                && eu.Y > minimo.Y && eu.Y < maximo.Y
                && eu.Z > minimo.Z && eu.Z < maximo.Z;
        }

        private void Perseguir()
        {
            if (_etapa == 0)
                _etapaDesde = Game.GameTime;

            Vector3 posicao = PosicaoDaEtapa();
            Function.Call(Hash.TASK_PLANE_CHASE, Jogador, _alvo, posicao.X, posicao.Y, posicao.Z);
            Log.Info("Encostar no avião: etapa " + _etapa + ", posição " + posicao + ".");
        }
    }
}

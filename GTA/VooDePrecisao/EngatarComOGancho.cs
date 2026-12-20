using System;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Manobra do Cargobob: vai até a carga, fica em cima, desce devagar até a
    /// ponta do gancho (ou do ímã) encostar, espera o jogo prender e sobe. A carga
    /// é a coisa do marcador seguido ou, sem ela, o veículo mais perto. Se o
    /// gancho encosta e o jogo não prende, o mod prende, porque o gancho já está lá.
    /// </summary>
    internal sealed class EngatarComOGancho : JeitoDeVeiculo
    {
        private enum Fase { IndoAteACarga, Descendo, Subindo }

        private const float RaioDaBusca = 80f;

        // Chegada em cima da carga.
        private const float AlturaDeChegada = 15f;
        private const float EmCima = 3f;
        private const float NaAltura = 3f;
        private const float SaiuDeCima = 5f;
        private const float CargaAndou = 3f;

        // Descida: um metro a cada conferida, até a ponta ficar nesta folga do teto da carga.
        private const float PassoDeDescida = 1f;
        private const float FolgaDoEngate = 0.8f;
        private const int EncostadoSemPrenderMs = 2000;
        private const int TempoMaximoDescendoMs = 45000;

        // Depois de prender.
        private const float SubidaComACarga = 20f;
        private const float SubiuOBastante = 3f;
        private const int TempoMaximoSubindoMs = 10000;

        private const float RaioDaTarefa = 1f;
        private const int FolgaDoChaoNoCaminho = 2;
        private const float SemDirecaoFinal = -1f;
        private const float FreadaPadraoDoJogo = -1f;

        private readonly Func<AlvoDePrecisao> _lerAlvo;

        private Entity _carga;
        private string _nome;
        private Fase _fase;
        private int _faseDesde;
        private float _alturaDaDescida;
        private int _encostadoDesde;
        private Vector3 _ultimoPedido;

        public EngatarComOGancho(Func<AlvoDePrecisao> lerAlvo) : base(minimaKmh: 10, inicialKmh: 40, maximaKmh: 120)
        {
            _lerAlvo = lerAlvo;
        }

        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool EstaNoAr => Veiculo != null && Veiculo.Exists() && Veiculo.IsInAir;

        protected override string AvisoDeQuebra => Texto.De("O helicóptero quebrou.");

        public override bool Serve(Vehicle veiculo) => false;

        /// <summary>Também escolhe a carga: sem carga não há o que fazer.</summary>
        public override string RecusaParaLigar()
        {
            if (!Cargobob.Eh(Veiculo))
                return Texto.De("Este helicóptero não tem gancho. Use pairar sobre o alvo.");
            if (Cargobob.Carga(Veiculo) != null)
                return Texto.De("Já tem carga presa. Solte antes de engatar outra.");

            _carga = EscolherCarga();
            return _carga == null
                ? Texto.De("Nenhum veículo pra engatar por perto. Siga com o bipe o marcador do que você quer levantar.")
                : null;
        }

        public override void Partir(Vector3? destino)
        {
            _nome = Cargobob.NomeDaCarga(_carga);
            string aviso = "";
            if (!Cargobob.TemCorda(Veiculo))
            {
                Cargobob.BaixarGancho(Veiculo);
                aviso = Texto.De("Gancho baixado.") + " ";
            }

            IrAteACarga();
            Fala.Pedir(aviso + Texto.De("Indo engatar {0}. {1}.", _nome, AteLa(_carga.Position)));
        }

        public override void IrPara(Vector3 destino)
        {
        }

        public override FimDoPiloto Conferir()
        {
            if (!_carga.Exists())
                return new FimDoPiloto(Texto.De("A carga sumiu. Você está no controle."));

            if (_fase != Fase.Subindo && Cargobob.Levando(Veiculo, _carga))
            {
                Subir();
                return null;
            }

            switch (_fase)
            {
                case Fase.IndoAteACarga: ConferirIda(); return null;
                case Fase.Descendo: return ConferirDescida();
                default: return ConferirSubida();
            }
        }

        protected override void AplicarVelocidade()
        {
            if (_fase == Fase.IndoAteACarga)
                IrAteACarga();
        }

        public override void Encerrar()
        {
            // Ímã ligado sem nada preso puxaria o primeiro carro que passasse por baixo.
            if (Veiculo != null && Veiculo.Exists() && Cargobob.TemIma(Veiculo) && Cargobob.Carga(Veiculo) == null)
                Cargobob.LigarIma(Veiculo, false);
        }

        private Entity EscolherCarga()
        {
            AlvoDePrecisao alvo = _lerAlvo();
            if (alvo?.Coisa != null && alvo.Coisa.Exists() && !(alvo.Coisa is Ped) && alvo.Coisa.Handle != Veiculo.Handle)
                return alvo.Coisa;

            Vector3 aqui = Veiculo.Position;
            return World.GetNearbyVehicles(aqui, RaioDaBusca)
                .Where(v => v.Exists() && v.Handle != Veiculo.Handle && !v.IsAircraft && !v.IsDead
                    && !Jogador.IsInVehicle(v))
                .OrderBy(v => Geometria.Distancia2D(aqui, v.Position))
                .FirstOrDefault();
        }

        private float TopoDaCarga
        {
            get
            {
                var (_, maximo) = _carga.Model.Dimensions;
                return _carga.Position.Z + maximo.Z;
            }
        }

        // Ida

        private void IrAteACarga()
        {
            MudarDeFase(Fase.IndoAteACarga);
            Mandar(_carga.Position, TopoDaCarga + AlturaDeChegada);
        }

        private void ConferirIda()
        {
            float alturaQueQuero = TopoDaCarga + AlturaDeChegada;
            if (Geometria.Distancia2D(_ultimoPedido, _carga.Position) > CargaAndou)
                Mandar(_carga.Position, alturaQueQuero);

            if (Geometria.Distancia2D(Veiculo.Position, _carga.Position) > EmCima
                || Math.Abs(BarrigaDoHelicoptero() - alturaQueQuero) > NaAltura)
                return;

            MudarDeFase(Fase.Descendo);
            _alturaDaDescida = alturaQueQuero;
            _encostadoDesde = 0;
            if (Cargobob.TemIma(Veiculo))
                Cargobob.LigarIma(Veiculo, true);
            Fala.Pedir(Texto.De("Em cima de {0}. Descendo o gancho.", _nome));
        }

        // Descida

        private FimDoPiloto ConferirDescida()
        {
            if (PassouNaFase(TempoMaximoDescendoMs))
                return new FimDoPiloto(Texto.De("Não consegui engatar {0}. Você está no controle.", _nome));

            Vector3 ponta = Cargobob.PontaDaCorda(Veiculo) ?? Veiculo.Position;
            if (Geometria.Distancia2D(ponta, _carga.Position) > SaiuDeCima)
            {
                // Ventou ou a carga andou: centraliza antes de descer mais.
                _encostadoDesde = 0;
                Mandar(_carga.Position, _alturaDaDescida);
                return null;
            }

            if (ponta.Z - TopoDaCarga > FolgaDoEngate)
            {
                _encostadoDesde = 0;
                _alturaDaDescida -= PassoDeDescida;
                Mandar(_carga.Position, _alturaDaDescida);
                return null;
            }

            int agora = Game.GameTime;
            if (_encostadoDesde == 0)
                _encostadoDesde = agora;
            else if (agora - _encostadoDesde > EncostadoSemPrenderMs && _carga is Vehicle veiculo && Cargobob.TemGancho(Veiculo))
            {
                Cargobob.Prender(Veiculo, veiculo);
                Log.Info("Engatar: o gancho encostou e o jogo não prendeu. O mod prendeu " + veiculo.Handle + ".");
            }

            return null;
        }

        // Subida

        private void Subir()
        {
            MudarDeFase(Fase.Subindo);
            Mandar(Veiculo.Position, BarrigaDoHelicoptero() + SubidaComACarga);
            Fala.Pedir(Texto.De("{0} engatado. Subindo.", _nome), PrioridadeDaFala.Critica);
        }

        private FimDoPiloto ConferirSubida()
        {
            bool subiu = Math.Abs(BarrigaDoHelicoptero() - _ultimoPedido.Z) <= SubiuOBastante;
            if (!subiu && !PassouNaFase(TempoMaximoSubindoMs))
                return null;

            return Cargobob.Levando(Veiculo, _carga)
                ? new FimDoPiloto(Texto.De("Carga presa. Você está no controle."))
                : new FimDoPiloto(Texto.De("A carga soltou. Você está no controle."));
        }

        // Comum

        private void MudarDeFase(Fase fase)
        {
            _fase = fase;
            _faseDesde = Game.GameTime;
            Log.Info("Engatar: " + fase + ", altitude " + Veiculo.Position.Z.ToString("F0") + " m.");
        }

        private bool PassouNaFase(int milissegundos) => Game.GameTime - _faseDesde > milissegundos;

        /// <summary>A altura (Z) da parte de baixo do helicóptero.</summary>
        private float BarrigaDoHelicoptero()
        {
            var (minimo, _) = Veiculo.Model.Dimensions;
            return Veiculo.Position.Z + minimo.Z;
        }

        /// <param name="barriga">Onde a parte de baixo do helicóptero deve ficar (Z).</param>
        private void Mandar(Vector3 sobre, float barriga)
        {
            var (minimo, _) = Veiculo.Model.Dimensions;
            float centro = barriga - minimo.Z;
            _ultimoPedido = new Vector3(sobre.X, sobre.Y, barriga);
            Missao = VehicleMissionType.GoTo;
            Jogador.Task.StartHeliMission(Veiculo, new Vector3(sobre.X, sobre.Y, centro), Missao, VelocidadeMs,
                RaioDaTarefa, (int)Math.Ceiling(centro), FolgaDoChaoNoCaminho, SemDirecaoFinal, FreadaPadraoDoJogo,
                HeliMissionFlags.StartEngineImmediately);
        }
    }
}

using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Segue uma pessoa a pé, de longe: anda atrás dela na distância pedida e corre
    /// só quando fica muito pra trás.
    /// </summary>
    internal sealed class SeguirDeLongeAPe : JeitoDeIr
    {
        private const string NomeDaTarefa = "SCRIPT_TASK_FOLLOW_TO_OFFSET_OF_ENTITY";

        // Ritmos do jogo: 1 anda, 2 corre.
        private const float RitmoAndando = 1f;
        private const float RitmoCorrendo = 2f;
        private const int SemLimiteDeTempo = -1;

        /// <summary>Folga em volta do ponto atrás do alvo: sem ela, o personagem fica dando passinhos.</summary>
        private const float FolgaDoPonto = 3f;

        private const int IntervaloDoRegistroMs = 5000;

        private readonly Func<Entity> _lerAlvo;
        private readonly DistanciaDeSeguir _distancia = new DistanciaDeSeguir(8f, 20f, 60f, 5f);
        private readonly Intervalo _registro = new Intervalo(IntervaloDoRegistroMs);
        private Ped _alvo;
        private bool _correndo;

        /// <param name="lerAlvo">Quem o jogador escolheu com o marcador, ou null.</param>
        public SeguirDeLongeAPe(Func<Entity> lerAlvo)
        {
            _lerAlvo = lerAlvo;
        }

        /// <summary>
        /// O próprio jeito troca de alvo quando o jogador escolhe outra pessoa ou veículo.
        /// Escolher um lugar não larga o alvo: seguir de longe só para na tecla.
        /// </summary>
        public override DestinoDoJeito Destino => DestinoDoJeito.Proprio;

        public override bool Serve(Vehicle veiculo) => veiculo == null && PessoaAPe(_lerAlvo()) != null;

        /// <summary>A pessoa do alvo, se ela está a pé.</summary>
        public static Ped PessoaAPe(Entity alvo) =>
            alvo is Ped pessoa && pessoa.Exists() && !pessoa.IsDead && !pessoa.IsInVehicle() ? pessoa : null;

        public override void Partir(Vector3? destino)
        {
            _alvo = PessoaAPe(_lerAlvo());
            _distancia.Reiniciar();
            _correndo = false;
            Mandar();
            Fala.Pedir(Texto.De("Seguindo {0} de longe, {1}. Mantendo {2}. Setas mudam a distância.",
                NomeDePessoa.De(_alvo), AteLa(_alvo.Position), TextoDeDistancia.Metros(_distancia.DesejadaM)));
        }

        public override void IrPara(Vector3 destino)
        {
        }

        public override string MotivoPraParar() =>
            Jogador.IsInVehicle() ? Texto.De("Você entrou num veículo.") : null;

        public override void MudarVelocidade(int sentido)
        {
            _distancia.Mudar(sentido);
            Mandar();
        }

        public override bool TarefaAindaEhMinha() => TarefaDoJogo.EstaAtiva(Jogador, NomeDaTarefa);

        public override FimDoPiloto Conferir()
        {
            Ped escolhido = PessoaAPe(_lerAlvo());
            if (escolhido != null && escolhido != _alvo)
            {
                _alvo = escolhido;
                _distancia.Reiniciar();
                Mandar();
                Fala.Pedir(Texto.De("Agora {0}, {1}.", NomeDePessoa.De(_alvo), AteLa(_alvo.Position)));
                return null;
            }

            if (!_alvo.Exists() || _alvo.IsDead)
                return new FimDoPiloto(Texto.De("Quem eu seguia sumiu. Você está no controle."));
            if (_alvo.IsInVehicle())
                return new FimDoPiloto(Texto.De("Quem eu seguia entrou num veículo, a {0}. Você está no controle.",
                    AteLa(_alvo.Position)));

            int agora = Game.GameTime;
            float distancia = Geometria.Distancia2D(Jogador.Position, _alvo.Position);
            string aviso = _distancia.Avisar(distancia, agora);
            if (aviso != null)
                Fala.Pedir(aviso);

            bool correr = _distancia.LongeDemais(distancia);
            if (correr != _correndo || !TarefaAindaEhMinha())
            {
                _correndo = correr;
                Mandar();
            }

            if (_registro.Passou(agora))
                Log.Info("Seguir de longe a pé: alvo a " + distancia.ToString("F0") + " m, "
                    + (_correndo ? "correndo." : "andando."));
            return null;
        }

        /// <summary>Um ponto atrás do alvo, na distância pedida, que anda junto com ele.</summary>
        private void Mandar()
        {
            Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, Jogador, _alvo,
                0f, -_distancia.DesejadaM, 0f,
                _correndo ? RitmoCorrendo : RitmoAndando, SemLimiteDeTempo, FolgaDoPonto, true);
        }
    }
}

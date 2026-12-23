using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A pé, atrás de alguém que anda ("Siga o Lamar"). Chegar nele não é o fim: o piloto
    /// espera do lado e vai atrás de novo, até o marcador mudar.
    ///
    /// Vai no passo da pessoa, como quem joga: anda se ela anda perto, corre se ela corre,
    /// e corre no máximo se ela dispara ou se ficou muito pra trás.
    /// </summary>
    internal sealed class PilotoAcompanhaPessoa : PilotoAPe
    {
        private const string NomeDaTarefa = "SCRIPT_TASK_FOLLOW_TO_OFFSET_OF_ENTITY";

        /// <summary>O lugar do jogador: um passo atrás da pessoa, sem empurrar.</summary>
        private const float AtrasM = 1.5f;
        private const float FolgaDoLugarM = 1f;
        private const int SemLimiteDeTempo = -1;

        private const float JuntoM = 4f;
        private const float FicandoPraTrasM = 6f;

        /// <summary>Acima disso, em m/s, a pessoa está correndo.</summary>
        private const float VelocidadeDeCorrida = 2.2f;

        /// <summary>Acima disso, em m/s, a pessoa corre no máximo. Correndo normal, o jogo vai a uns 5.</summary>
        private const float VelocidadeNoMaximo = 5.8f;

        /// <summary>Abaixo disso ela parou de disparar. A folga evita trocar de passo a cada passada.</summary>
        private const float VoltouACorrerNormal = 4.8f;

        // Tão pra trás, só correndo no máximo pra alcançar; perto de novo, volta ao passo dela.
        private const float MuitoPraTrasM = 12f;
        private const float AlcancouM = 6f;

        // Uma cerca no meio trava quem só vai atrás: aí o caminho é o da malha do jogo.
        private const int TravadoMs = 4000;
        private const int TentativasNoMesmoLugar = 4;
        private const float AndouM = 5f;

        /// <summary>Entre um objetivo e outro o marcador some por um instante, e a pessoa continua andando.</summary>
        private const int SemMarcadorMs = 6000;

        private readonly Func<Ped> _lerPessoa;
        private readonly DetectorDeParado _parado = new DetectorDeParado(TravadoMs);
        private readonly Tentativas _tentativas = new Tentativas(TentativasNoMesmoLugar);
        private readonly Persistencia _semMarcador = new Persistencia();
        private float _ritmoMandado;
        private bool _contornando;
        private Vector3 _ponto;

        /// <param name="lerPessoa">Quem o marcador seguido aponta, a pé e sem ser inimigo, ou null.</param>
        public PilotoAcompanhaPessoa(Func<Ped> lerPessoa, CombateDoPiloto combate, Func<bool> temPressa)
            : base(() => true, combate, temPressa)
        {
            _lerPessoa = lerPessoa;
        }

        public Ped Pessoa { get; private set; }

        public override DestinoDoJeito Destino => DestinoDoJeito.Alvo;

        public override ModoDoPiloto Modo => ModoDoPiloto.Perseguir;

        public override bool Serve(Vehicle veiculo) => veiculo == null && _lerPessoa() != null;

        public override string RecusaDoDestino(Vector3? destino) =>
            _lerPessoa() != null ? null : base.RecusaDoDestino(destino);

        public override void Partir(Vector3? destino)
        {
            Pessoa = _lerPessoa();
            _contornando = false;
            _ritmoMandado = 0f;
            _semMarcador.Zerar();
            _parado.Reiniciar();
            _tentativas.Reiniciar(Jogador.Position);
            base.Partir(Pessoa.Position);
        }

        protected override string FalaDaPartida(string ateLa) =>
            Texto.De("Acompanhando {0}, {1}. Pra assumir o controle, ande.", NomeDePessoa.De(Pessoa), ateLa);

        public override FimDoPiloto Conferir()
        {
            if (!Pessoa.Exists() || Pessoa.IsDead)
                return new FimDoPiloto(Texto.De("Quem eu seguia sumiu. Você está no controle."));
            if (Pessoa.IsInVehicle())
                return new FimDoPiloto(Texto.De("Quem eu seguia entrou num veículo, a {0}. Você está no controle.",
                    AteLa(Pessoa.Position)));

            int agora = Game.GameTime;
            if (_semMarcador.Durou(_lerPessoa() != Pessoa, agora, SemMarcadorMs))
                return new FimDoPiloto(Texto.De("Parei de acompanhar {0}.", NomeDePessoa.De(Pessoa)),
                    PrioridadeDaFala.Informativa);

            float falta = Geometria.Distancia2D(Jogador.Position, Pessoa.Position);
            if (falta <= JuntoM)
                _parado.Reiniciar();
            else if (_parado.Travou(Jogador.Speed, agora))
                return Contornar(falta);

            if (_contornando && falta <= JuntoM)
            {
                _contornando = false;
                MandarAndar();
                return null;
            }

            bool pontoVelho = (_contornando || Mirando) && Geometria.Distancia2D(_ponto, Pessoa.Position) > AndouM;
            if (pontoVelho || RitmoAtras(falta) != _ritmoMandado || (falta > JuntoM && !TarefaAindaEhMinha()))
                MandarAndar();
            return null;
        }

        public override bool TarefaAindaEhMinha() =>
            base.TarefaAindaEhMinha() || TarefaDoJogo.EstaAtiva(Jogador, NomeDaTarefa);

        protected override void MandarAndar()
        {
            _ritmoMandado = RitmoAtras(Geometria.Distancia2D(Jogador.Position, Pessoa.Position));
            if (_contornando || Mirando)
            {
                _ponto = Pessoa.Position;
                MudarPonto(_ponto);
                base.MandarAndar();
                return;
            }

            Function.Call(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, Jogador, Pessoa, 0f, -AtrasM, 0f,
                _ritmoMandado, SemLimiteDeTempo, FolgaDoLugarM, true);
        }

        /// <summary>O passo atrás da pessoa: o dela, e no máximo pra alcançar. O escolhido nas setas e a luta contam por cima.</summary>
        private float RitmoAtras(float falta)
        {
            if (DaPraAndar(falta))
                return RitmoAndando;
            if (Furtivo || Ritmo == RitmoAndando)
                return Ritmo;

            bool disparando = _ritmoMandado >= RitmoNoMaximo;
            bool elaNoMaximo = Pessoa.Speed > (disparando ? VoltouACorrerNormal : VelocidadeNoMaximo);
            bool muitoPraTras = falta > (disparando ? AlcancouM : MuitoPraTrasM);
            return elaNoMaximo || muitoPraTras ? RitmoMaisRapido : Ritmo;
        }

        /// <summary>Perto de quem vai devagar, correr é passar na frente. Com folga, pra não trocar de passo a toda hora.</summary>
        private bool DaPraAndar(float falta) =>
            Pessoa.Speed < VelocidadeDeCorrida && falta <= (_ritmoMandado == RitmoAndando ? FicandoPraTrasM : JuntoM);

        private FimDoPiloto Contornar(float falta)
        {
            if (!_tentativas.PodeTentar(Jogador.Position))
                return new FimDoPiloto(Texto.De("Não achei caminho até {0}. Parei. Você está no controle.",
                    NomeDePessoa.De(Pessoa)));

            Log.Info("Acompanhar: parado a " + falta.ToString("F0") + " m, indo pela malha de caminhos.");
            _contornando = true;
            _parado.Reiniciar();
            MandarAndar();
            return null;
        }
    }
}

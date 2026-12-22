using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A pé: o personagem anda até o waypoint pela malha de caminhos do jogo. A
    /// malha só existe perto do jogador, então um caminho longo é feito em trechos:
    /// quando um acaba, o mod pede o próximo.
    ///
    /// O passo é o de quem joga: corre (o analógico todo, ou Shift tocado), e corre no
    /// máximo (A tocado sem parar, ou Shift segurado) quando a missão tem pressa ou
    /// tem gente atacando, se o jogo deixar correr ali.
    /// </summary>
    internal class PilotoAPe : JeitoDeIr
    {
        private const string NomeDaTarefa = "SCRIPT_TASK_FOLLOW_NAV_MESH_TO_COORD";
        private const string NomeDaTarefaMirando = "SCRIPT_TASK_GO_TO_COORD_WHILE_AIMING_AT_ENTITY";

        // Ritmos do jogo: 1 anda, 2 corre, 3 corre o mais que pode.
        protected const float RitmoAndando = 1f;
        protected const float RitmoCorrendo = 2f;
        protected const float RitmoNoMaximo = 3f;

        /// <summary>O passo que o jogador escolhe com as setas.</summary>
        private enum Passo { Andar, Correr, NoMaximo }

        /// <summary>Tão perto do destino o jogo começa a frear, andando com a arma apontada.</summary>
        private const float FreiaMirandoM = 0.5f;

        /// <summary>De 0 a 100. O jogador não mira sozinho aqui, então o tiro dele tem que valer.</summary>
        private const int PontariaDoPiloto = 90;

        /// <summary>Tiros curtos seguidos não podem baixar e erguer a arma a cada um.</summary>
        private const int ArmaErguidaDepoisDoTiroMs = 600;

        private const float RaioDeChegada = 3f;

        /// <summary>Marcador de missão tem que ser pisado.</summary>
        private const float RaioNoLugarExato = 1f;
        private const float RaioDaTarefa = 1f;
        private const int SemLimiteDeTempo = -1;
        private const int SemPontariaGuardada = -1;

        /// <summary>Destino fora da malha carregada: vai até onde dá em vez de nem sair do lugar.</summary>
        private const int IrAteOndeDer = 4;

        /// <summary>Valor do jogo pra "termine virado pra qualquer lado".</summary>
        private const float SemDirecaoFinal = 40000f;

        /// <summary>Daqui pra perto, o chão do destino já deve estar carregado.</summary>
        private const float DistanciaPraAcertarODestino = 100f;

        /// <summary>O lugar onde dá pra pisar pode ficar até essa distância do waypoint.</summary>
        private const float DesvioMaximoDoDestino = 60f;

        // Lugar seguro: não isolado, fora de interior e da água.
        private const int FiltroDoLugarSeguro = 2 | 4 | 8;

        private const int EsperaDepoisDeMandarMs = 1500;
        private const float VelocidadeDeParado = 0.2f;
        private const int TempoParadoMs = 5000;
        private const int TentativasNoMesmoLugar = 3;

        // Andar em círculos também é travar: tem que chegar mais perto nesse tempo.
        private const int TempoSemChegarMaisPertoMs = 180000;
        private const float AvancoMinimo = 10f;

        private readonly DetectorDeParado _parado = new DetectorDeParado(TempoParadoMs);
        private readonly Tentativas _tentativas = new Tentativas(TentativasNoMesmoLugar);
        private readonly VigiaDeAvanco _avanco = new VigiaDeAvanco(TempoSemChegarMaisPertoMs, AvancoMinimo);

        private readonly Func<bool> _destinoEhExato;
        private readonly CombateDoPiloto _combate;
        private readonly Func<bool> _temPressa;
        private readonly CorridaLiberada _corrida = new CorridaLiberada();
        private Ped _alvoDaMira;
        private bool _atirando;
        private bool _emPerigo;
        private int _pontariaDeAntes = SemPontariaGuardada;
        private bool _exato;
        /// <summary>O passo das setas, ou null: aí a missão decide entre correr e correr no máximo.</summary>
        private Passo? _escolha;
        private bool _pressa;
        private bool _podeNoMaximo = true;
        private bool _furtivo;
        private int _atirouEm = -ArmaErguidaDepoisDoTiroMs;
        private Vector3 _waypoint;
        private Vector3 _alvo;
        private bool _alvoAcertado;
        private int _mandadoEm;
        private bool _soltouOMovimento;

        /// <param name="destinoEhExato">Se o destino é um ponto pra pisar em cima, com a altura certa, e não um lugar no mapa.</param>
        /// <param name="temPressa">A missão pede pressa: corrida, perseguição, fuga ou prazo.</param>
        public PilotoAPe(Func<bool> destinoEhExato, CombateDoPiloto combate, Func<bool> temPressa)
        {
            _destinoEhExato = destinoEhExato;
            _combate = combate;
            _temPressa = temPressa;
        }

        /// <summary>O passo escolhido nas setas, ou o da missão: no máximo com pressa, correndo sem.</summary>
        private Passo PassoAtual => _escolha ?? (_pressa ? Passo.NoMaximo : Passo.Correr);

        /// <summary>
        /// Agachado, anda pra não ser ouvido. Atacado, corre no máximo mesmo tendo escolhido andar.
        /// Fora isso, o passo de agora.
        /// </summary>
        protected float Ritmo
        {
            get
            {
                if (_furtivo)
                    return RitmoAndando;
                if (_emPerigo)
                    return RitmoMaisRapido;
                switch (PassoAtual)
                {
                    case Passo.Andar: return RitmoAndando;
                    case Passo.NoMaximo: return RitmoMaisRapido;
                    default: return RitmoCorrendo;
                }
            }
        }

        /// <summary>O passo mais rápido que dá agora: no máximo, se o jogo deixa correr assim aqui.</summary>
        protected float RitmoMaisRapido => _furtivo ? RitmoAndando : _podeNoMaximo ? RitmoNoMaximo : RitmoCorrendo;

        /// <summary>Agachado: correr estragaria.</summary>
        protected bool Furtivo => _furtivo;

        /// <summary>Indo com a arma apontada pra alguém: a tarefa é outra, e o ponto dela não anda.</summary>
        protected bool Mirando => _alvoDaMira != null;

        public override bool Serve(Vehicle veiculo) => veiculo == null;

        public override string RecusaParaLigar()
        {
            if (Jogador.IsSwimming || Jogador.IsInWater)
                return Texto.De("Você está na água. Saia dela pra usar o piloto a pé.");

            bool firme = !Jogador.IsInAir && !Jogador.IsFalling && !Jogador.IsRagdoll
                && !Jogador.IsClimbing && !Jogador.IsGettingIntoVehicle;
            return firme ? null : Texto.De("Fique em pé no chão pra usar o piloto a pé.");
        }

        public override string RecusaDoDestino(Vector3? destino)
        {
            if (destino == null)
                return Texto.De("Marque um waypoint pra ir a pé até ele.");

            bool exato = _destinoEhExato();
            if (Geometria.Distancia2D(Jogador.Position, destino.Value) > (exato ? RaioNoLugarExato : RaioDeChegada))
                return null;
            return exato ? Texto.De("Você já está no objetivo. Se nada acontecer, escolha Se proteger no menu Comandos.") : Texto.De("Você já está no waypoint.");
        }

        public override void Partir(Vector3? destino)
        {
            _soltouOMovimento = false;
            Function.Call(Hash.SET_PED_PATH_MAY_ENTER_WATER, Jogador, false);
            _corrida.Zerar();
            _corrida.Ler(Game.GameTime);
            _pressa = _temPressa();
            _podeNoMaximo = _corrida.Liberada(Game.GameTime);

            _pontariaDeAntes = Jogador.Accuracy;
            Jogador.Accuracy = PontariaDoPiloto;
            LerCombate();
            IrPara(destino.Value);
            Fala.Pedir(FalaDaPartida(AteLa(destino.Value)));
        }

        protected virtual string FalaDaPartida(string ateLa)
        {
            float ritmo = Ritmo;
            if (_exato)
            {
                return ritmo >= RitmoNoMaximo ? Texto.De("Correndo no máximo até o objetivo. {0}. Pra assumir o controle, ande.", ateLa)
                    : ritmo > RitmoAndando ? Texto.De("Correndo até o objetivo. {0}. Pra assumir o controle, ande.", ateLa)
                    : Texto.De("Andando até o objetivo. {0}. Pra assumir o controle, ande.", ateLa);
            }

            return ritmo >= RitmoNoMaximo ? Texto.De("Correndo no máximo até o waypoint. {0}. Pra assumir o controle, ande.", ateLa)
                : ritmo > RitmoAndando ? Texto.De("Correndo até o waypoint. {0}. Pra assumir o controle, ande.", ateLa)
                : Texto.De("Andando até o waypoint. {0}. Pra assumir o controle, ande.", ateLa);
        }

        public override void IrPara(Vector3 destino)
        {
            _waypoint = destino;
            _alvo = destino;
            _exato = _destinoEhExato();
            // Dentro de um prédio, procurar o chão pelo alto daria o telhado, e o lugar seguro, a calçada.
            _alvoAcertado = _exato;

            // Longe, o chão exato não está carregado, e a altura 0 ficaria debaixo da terra.
            if (!_exato && !Relevo.TentarChao(destino, out _))
                _alvo.Z = Relevo.MaisBaixoEm(destino);

            _parado.Reiniciar();
            _tentativas.Reiniciar(Jogador.Position);
            _avanco.Reiniciar(-Geometria.Distancia2D(Jogador.Position, destino), Game.GameTime);
            MandarAndar();
        }

        public override string MotivoPraParar()
        {
            // A morte é motivo de qualquer piloto, e quem avisa é a parte comum.
            if (Jogador.IsDead)
                return null;
            if (Jogador.IsInVehicle())
                return Texto.De("Você entrou num veículo.");
            return Jogador.IsSwimming ? Texto.De("Você caiu na água.") : null;
        }

        public override FimDoPiloto ConferirTodoFrame()
        {
            if (ModPrincipal.MenuDePausaAberto)
                return null;

            // Quem ligou o piloto andando ainda está com a tecla apertada: só vale
            // um aperto novo.
            bool mexendo = JogadorQuerAndar();
            if (!mexendo)
                _soltouOMovimento = true;

            if (mexendo && _soltouOMovimento)
                return new FimDoPiloto(Texto.De("Piloto desligado. Você está no controle."), PrioridadeDaFala.Informativa);

            _corrida.Ler(Game.GameTime);

            // Só manda de novo quando algo muda: a tarefa recomeça a cada vez.
            bool mudouOPasso = LerPressa();
            if (PodeRefazerATarefa && (LerCombate() | mudouOPasso))
                MandarAndar();
            return null;
        }

        /// <summary>A pressa da missão e se o jogo deixa correr no máximo. True se o passo mudou.</summary>
        private bool LerPressa()
        {
            bool pressa = _temPressa();
            bool podeNoMaximo = _corrida.Liberada(Game.GameTime);
            if (pressa == _pressa && podeNoMaximo == _podeNoMaximo)
                return false;

            float ritmoAntes = Ritmo;
            float maisRapidoAntes = RitmoMaisRapido;
            _pressa = pressa;
            _podeNoMaximo = podeNoMaximo;
            FalarMudancaDoPasso(ritmoAntes >= RitmoNoMaximo);
            return Ritmo != ritmoAntes || RitmoMaisRapido != maisRapidoAntes;
        }

        /// <summary>Quem enxerga vê o personagem disparar ou frear; quem ouve precisa da fala.</summary>
        private void FalarMudancaDoPasso(bool noMaximoAntes)
        {
            bool noMaximo = Ritmo >= RitmoNoMaximo;
            if (noMaximo == noMaximoAntes || _emPerigo)
                return;

            if (noMaximo)
                Fala.Pedir(Texto.De("Correndo no máximo."));
            else if (!_podeNoMaximo)
                Fala.Pedir(Texto.De("Aqui o jogo não deixa correr no máximo."));
            Log.Info("Piloto a pé: pressa " + _pressa + ", correr no máximo liberado " + _podeNoMaximo + ".");
        }

        /// <summary>Se a tarefa de agora é a de andar, que pode recomeçar por causa da luta.</summary>
        protected virtual bool PodeRefazerATarefa => true;

        /// <summary>Em quem mirar, se atira e se corre. True se algo mudou.</summary>
        private bool LerCombate()
        {
            Ped alvo = _combate.Alvo();
            bool atirando = alvo != null && _combate.Atirando();
            if (atirando)
                _atirouEm = Game.GameTime;

            // Com a arma erguida o personagem vai bem mais devagar: sem atirar, é melhor correr.
            if (Game.GameTime - _atirouEm >= ArmaErguidaDepoisDoTiroMs)
                alvo = null;

            bool emPerigo = _combate.EmPerigo();
            bool furtivo = _combate.Furtivo();
            if (alvo == _alvoDaMira && atirando == _atirando && emPerigo == _emPerigo && furtivo == _furtivo)
                return false;

            _furtivo = furtivo;

            _alvoDaMira = alvo;
            _atirando = atirando;
            _emPerigo = emPerigo;
            return true;
        }

        public override FimDoPiloto Conferir()
        {
            float falta = Geometria.Distancia2D(Jogador.Position, _alvo);
            if (falta <= (_exato ? RaioNoLugarExato : RaioDeChegada))
                return Chegada();

            if (!_alvoAcertado)
                AcertarAlvo();

            int agora = Game.GameTime;
            if (_avanco.Parou(-Geometria.Distancia2D(Jogador.Position, _alvo), agora))
                return SemCaminho();

            if (agora - _mandadoEm < EsperaDepoisDeMandarMs)
                return null;

            // A tarefa acaba sozinha no fim de um trecho, ou quando não acha caminho.
            bool acabou = Jogador.Speed < VelocidadeDeParado && !TarefaAindaEhMinha();
            // Num carro ou numa pessoa não dá pra pisar em cima: parar do lado é chegar.
            if (acabou && falta <= RaioDeChegada)
                return Chegada();
            return acabou || _parado.Travou(Jogador.Speed, agora) ? TentarDeNovo() : null;
        }

        /// <summary>Seta direita: andar, correr, correr no máximo. Esquerda volta.</summary>
        public override void MudarVelocidade(int sentido)
        {
            Passo novo = (Passo)Numeros.Limitar((int)PassoAtual + Math.Sign(sentido), (int)Passo.Andar, (int)Passo.NoMaximo);
            if (novo == PassoAtual)
            {
                _escolha = novo;
                Fala.Pedir(novo == Passo.NoMaximo ? Texto.De("Já está correndo no máximo.") : Texto.De("Já está andando."));
                return;
            }

            _escolha = novo;
            MandarAndar();
            if (novo == Passo.NoMaximo)
                Fala.Pedir(_podeNoMaximo ? Texto.De("Correndo no máximo.") : Texto.De("Correndo. Aqui o jogo não deixa correr no máximo."));
            else
                Fala.Pedir(novo == Passo.Correr ? Texto.De("Correndo.") : Texto.De("Andando."));
        }

        public override bool TarefaAindaEhMinha() => 
            TarefaDoJogo.EstaAtiva(Jogador, NomeDaTarefa) || TarefaDoJogo.EstaAtiva(Jogador, NomeDaTarefaMirando);

        public override void Encerrar()
        {
            Function.Call(Hash.SET_PED_PATH_MAY_ENTER_WATER, Jogador, true);
            _alvoDaMira = null;
            _atirando = _emPerigo = false;
            if (_pontariaDeAntes == SemPontariaGuardada)
                return;

            Jogador.Accuracy = _pontariaDeAntes;
            _pontariaDeAntes = SemPontariaGuardada;
        }

        /// <summary>Troca o ponto sem zerar as contagens de quem está travado.</summary>
        protected void MudarPonto(Vector3 ponto) => _waypoint = _alvo = ponto;

        protected virtual void MandarAndar()
        {
            _mandadoEm = Game.GameTime;
            if (_alvoDaMira != null)
            {
                // Mirando não dá pra correr o mais que pode: o passo mais rápido é o de correr.
                Function.Call(Hash.TASK_GO_TO_COORD_WHILE_AIMING_AT_ENTITY, Jogador, _alvo.X, _alvo.Y, _alvo.Z,
                    _alvoDaMira, RitmoCorrendo, _atirando, RaioDaTarefa, FreiaMirandoM, true, IrAteOndeDer, true,
                    (uint)FiringPattern.FullAuto, SemLimiteDeTempo);
                return;
            }

            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, Jogador, _alvo.X, _alvo.Y, _alvo.Z,
                Ritmo, SemLimiteDeTempo, RaioDaTarefa, IrAteOndeDer, SemDirecaoFinal);
        }

        /// <summary>
        /// O waypoint pode cair num telhado ou dentro de um prédio. De perto, troca
        /// pelo lugar mais próximo onde dá pra pisar.
        /// </summary>
        private void AcertarAlvo()
        {
            if (Geometria.Distancia2D(Jogador.Position, _waypoint) > DistanciaPraAcertarODestino
                || !Relevo.TentarChao(_waypoint, out float chao))
                return;

            _alvoAcertado = true;
            _alvo = new Vector3(_waypoint.X, _waypoint.Y, chao);

            Vector3 seguro = World.GetSafeCoordForPed(_alvo, false, FiltroDoLugarSeguro);
            float desvio = Geometria.Distancia2D(seguro, _waypoint);

            // Quase sempre é a calçada. Se ela fica mais longe do destino do que o jogador já está, só atrapalha.
            bool aproxima = desvio < Geometria.Distancia2D(Jogador.Position, _waypoint);
            if (seguro != Vector3.Zero && aproxima && desvio <= DesvioMaximoDoDestino)
                _alvo = seguro;

            MandarAndar();
        }

        private FimDoPiloto TentarDeNovo()
        {
            if (!_tentativas.PodeTentar(Jogador.Position))
                return SemCaminho();

            // Um trecho novo é normal e não vira fala; repetir no mesmo lugar é.
            if (_tentativas.Repetindo)
                Fala.Pedir(Texto.De("Refazendo o caminho."));

            Log.Info("Piloto a pé: tarefa refeita a "
                + Geometria.Distancia2D(Jogador.Position, _alvo).ToString("F0") + " m do destino.");
            _parado.Reiniciar();
            MandarAndar();
            return null;
        }

        protected virtual FimDoPiloto Chegada()
        {
            bool noWaypoint = Geometria.Distancia2D(Jogador.Position, _waypoint) <= RaioDeChegada * 2f;
            return new FimDoPiloto(noWaypoint
                ? Texto.De("Chegou ao destino. Você está no controle.")
                : Texto.De("Cheguei ao ponto mais perto que dá a pé. Waypoint a {0}. Você está no controle.",
                    AteLa(_waypoint)));
        }

        protected virtual FimDoPiloto SemCaminho()
        {
            return new FimDoPiloto(Texto.De("Não achei caminho a pé. Parei. Waypoint a {0}. Você está no controle.",
                AteLa(_waypoint)));
        }

        private static bool JogadorQuerAndar()
        {
            return ControlesDoJogador.MexeuPraAndar()
                || Game.IsControlPressed(Control.Jump)
                || Game.IsControlPressed(Control.Enter);
        }
    }
}

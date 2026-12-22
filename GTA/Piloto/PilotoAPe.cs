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
    /// </summary>
    internal class PilotoAPe : JeitoDeIr
    {
        private const string NomeDaTarefa = "SCRIPT_TASK_FOLLOW_NAV_MESH_TO_COORD";
        private const string NomeDaTarefaMirando = "SCRIPT_TASK_GO_TO_COORD_WHILE_AIMING_AT_ENTITY";

        // Ritmos do jogo: 1 anda, 2 corre, 3 corre o mais que pode.
        protected const float RitmoAndando = 1f;
        private const float RitmoCorrendo = 2f;
        private const float RitmoFugindo = 3f;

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
        private Ped _alvoDaMira;
        private bool _atirando;
        private bool _emPerigo;
        private int _pontariaDeAntes = SemPontariaGuardada;
        private bool _exato;
        private bool _correndo = true;
        private bool _furtivo;
        private int _atirouEm = -ArmaErguidaDepoisDoTiroMs;
        private Vector3 _waypoint;
        private Vector3 _alvo;
        private bool _alvoAcertado;
        private int _mandadoEm;
        private bool _soltouOMovimento;

        /// <param name="destinoEhExato">Se o destino é um ponto pra pisar em cima, com a altura certa, e não um lugar no mapa.</param>
        public PilotoAPe(Func<bool> destinoEhExato, CombateDoPiloto combate)
        {
            _destinoEhExato = destinoEhExato;
            _combate = combate;
        }

        protected float Ritmo => _furtivo ? RitmoAndando : _emPerigo ? RitmoFugindo : _correndo ? RitmoCorrendo : RitmoAndando;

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

            _pontariaDeAntes = Jogador.Accuracy;
            Jogador.Accuracy = PontariaDoPiloto;
            LerCombate();
            IrPara(destino.Value);
            Fala.Pedir(FalaDaPartida(AteLa(destino.Value)));
        }

        protected virtual string FalaDaPartida(string ateLa)
        {
            bool correndo = Ritmo > RitmoAndando;
            if (_exato)
            {
                return correndo
                    ? Texto.De("Correndo até o objetivo. {0}. Pra assumir o controle, ande.", ateLa)
                    : Texto.De("Andando até o objetivo. {0}. Pra assumir o controle, ande.", ateLa);
            }

            return correndo
                ? Texto.De("Correndo até o waypoint. {0}. Pra assumir o controle, ande.", ateLa)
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

            // Só manda de novo quando algo muda: a tarefa recomeça a cada vez.
            if (PodeRefazerATarefa && LerCombate())
                MandarAndar();
            return null;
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

        public override void MudarVelocidade(int sentido)
        {
            bool correr = sentido > 0;
            if (correr == _correndo)
            {
                Fala.Pedir(correr ? Texto.De("Já está correndo.") : Texto.De("Já está andando."));
                return;
            }

            _correndo = correr;
            MandarAndar();
            Fala.Pedir(correr ? Texto.De("Correndo.") : Texto.De("Andando."));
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

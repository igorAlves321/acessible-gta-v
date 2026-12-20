using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    public enum OrdemDoSeguranca
    {
        Seguir,
        Ficar,

        /// <summary>O mordomo está dirigindo: nada pode mexer na tarefa dele.</summary>
        EmServico,
    }

    /// <summary>
    /// Um segurança criado pelo mod, e as ordens que ele entende. Quem segue está no
    /// grupo do jogador: andar atrás e entrar no carro é comportamento do próprio jogo.
    /// </summary>
    public sealed class Seguranca
    {
        /// <summary>O primeiro segurança é o mordomo.</summary>
        public const int NumeroDoMordomo = 1;

        private const float FolgaDoPosto = 4f;

        // Mais longe do posto que isso, ele corre em vez de andar.
        private const float LongeProPosto = 15f;
        private const int SemPrazo = -1;

        private readonly JeitoDeLutar _jeito;
        private bool _defende = true;
        private EstiloDeCombate _estilo = EstiloDeCombate.Equilibrado;
        private Vector3? _posto;

        /// <summary>Chame logo depois de criar a pessoa: o jeito de lutar que o jogo deu a ela é guardado aqui.</summary>
        public Seguranca(Ped pessoa, int numero)
        {
            Pessoa = pessoa;
            Numero = numero;
            _jeito = new JeitoDeLutar(pessoa);
        }

        public Ped Pessoa { get; }

        public int Numero { get; }

        public bool EhMordomo => Numero == NumeroDoMordomo;

        public string Nome => NomeDoNumero(Numero);

        public OrdemDoSeguranca Ordem { get; private set; }

        public VigiaDeAtraso Atraso { get; } = new VigiaDeAtraso();

        /// <summary>Em que faixa a vida estava na última leitura. A cura sobe sem aviso.</summary>
        public FaixasDeDano FaixasDaVida { get; } = AvisoDeVida.NovasFaixas();

        /// <summary>Foi mandado pra um lugar e ainda não chegou.</summary>
        public bool ACaminho { get; private set; }

        public bool Vivo => Pessoa.Exists() && !Pessoa.IsDead;

        /// <summary>Mandado cessar fogo: acompanha sem lutar, mesmo com "Defender" ligado.</summary>
        public bool SegurandoFogo { get; private set; }

        public static string NomeDoNumero(int numero) => numero == NumeroDoMordomo
            ? Texto.De("Mordomo")
            : Texto.De("Segurança {0}", numero);

        /// <summary>
        /// Entra no grupo do jogador. False se o jogo não deixou: aí ele fica parado
        /// onde está, e o aviso já foi falado.
        /// </summary>
        public bool Seguir()
        {
            Ordem = OrdemDoSeguranca.Seguir;
            _posto = null;
            ACaminho = false;
            Atraso.Zerar();
            AplicarDefesa();
            AplicarEstilo();
            Pessoa.Task.ClearAll();

            int grupoDoJogador = Pessoas.GrupoDoJogador();
            Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, Pessoa, grupoDoJogador);
            if (!Pessoas.EstaNoGrupo(Pessoa, grupoDoJogador))
            {
                FicarForaDoGrupo(grupoDoJogador);
                return false;
            }

            Pessoa.NeverLeavesGroup = true;
            return true;
        }

        /// <summary>Param de atirar e voltam a seguir, sem reagir a tiro até VoltarADefender. False como em Seguir.</summary>
        public bool CessarFogo()
        {
            SegurandoFogo = true;
            return Seguir();
        }

        /// <summary>
        /// O jogo não avisa quando recusa alguém no grupo. O motivo comum é o grupo
        /// cheio (o Chop ou um companheiro de missão também ocupam lugar), mas só é
        /// dito quando a contagem confirma.
        /// </summary>
        private void FicarForaDoGrupo(int grupoDoJogador)
        {
            int seguidores = Pessoas.SeguidoresDoGrupo(grupoDoJogador);
            Log.Info(Nome + " não entrou no grupo do jogador, que tem " + seguidores + " seguidores. Ficou parado.");
            Ficar();
            Fala.Pedir(seguidores >= Pessoas.MaximoDeSeguidores
                ? Texto.De("{0} ficou parado: seu grupo está cheio.", Nome)
                : Texto.De("{0} não conseguiu seguir você e ficou parado.", Nome), PrioridadeDaFala.Critica);
        }

        /// <summary>Fica onde está. Se estiver num veículo, desce primeiro.</summary>
        public void Ficar()
        {
            Ordem = OrdemDoSeguranca.Ficar;
            _posto = null;
            ACaminho = false;
            Atraso.Zerar();
            Pessoa.LeaveGroup();
            AplicarEstilo();

            if (Pessoa.IsInVehicle())
                Pessoa.Task.LeaveVehicle();
            else
                Pessoa.Task.ClearAll();
        }

        /// <summary>Vai a pé até o lugar e fica de guarda lá.</summary>
        public void IrPara(Vector3 lugar)
        {
            Ficar();
            _posto = lugar;
            ACaminho = true;
        }

        /// <summary>Luta contra a pessoa, mesmo com "Defender" desligado. Depois volta pra ordem que tinha.</summary>
        public void Atacar(Ped alvo)
        {
            ACaminho = false;
            Pessoa.Task.FightAgainst(alvo);
        }

        /// <summary>Sai do grupo e ignora tiro e susto, pra não largar o volante.</summary>
        public void EntrarEmServico()
        {
            Ordem = OrdemDoSeguranca.EmServico;
            _posto = null;
            ACaminho = false;
            Atraso.Zerar();
            Pessoa.LeaveGroup();
            Pessoa.BlockPermanentEvents = true;
            AplicarEstilo();
        }

        /// <summary>Desfaz o cessar-fogo: volta a reagir como a opção "Defender" manda.</summary>
        public void VoltarADefender()
        {
            if (!SegurandoFogo)
                return;

            SegurandoFogo = false;
            if (Ordem != OrdemDoSeguranca.EmServico)
                AplicarDefesa();
        }

        /// <summary>Guarda o estilo e põe na pessoa, conforme a ordem de agora: só quem segue fica colado no jogador.</summary>
        public void MudarEstilo(EstiloDeCombate estilo)
        {
            _estilo = estilo;
            AplicarEstilo();
        }

        public void Defender(bool defende)
        {
            _defende = defende;
            if (Ordem == OrdemDoSeguranca.EmServico)
                return;

            AplicarDefesa();

            // Quem já está lutando só para se a tarefa for tirada.
            if (!defende && Pessoa.IsInCombat)
                Pessoa.Task.ClearAll();
        }

        public void Curar(int colete)
        {
            Pessoa.Health = Pessoa.MaxHealth;
            Pessoa.Armor = colete;
        }

        /// <summary>Quem mandou ficar volta pro posto depois de uma luta. Chame de vez em quando.</summary>
        public void ManterPosto()
        {
            if (Ordem != OrdemDoSeguranca.Ficar || Pessoa.IsInVehicle() || Pessoa.IsInCombat)
                return;

            _posto = _posto ?? Pessoa.Position;
            float distancia = Geometria.Distancia2D(Pessoa.Position, _posto.Value);
            bool longe = distancia > FolgaDoPosto;
            if (longe && !TarefaDoJogo.EstaAtiva(Pessoa, "SCRIPT_TASK_FOLLOW_NAV_MESH_TO_COORD"))
                IrAoPosto(distancia > LongeProPosto);
            else if (!longe && !TarefaDoJogo.EstaAtiva(Pessoa, "SCRIPT_TASK_STAND_STILL"))
                Pessoa.Task.StandStill(SemPrazo);
        }

        /// <summary>True uma vez só, quando quem estava a caminho chega ao posto.</summary>
        public bool AcabouDeChegar()
        {
            if (!ACaminho || _posto == null || Geometria.Distancia2D(Pessoa.Position, _posto.Value) > FolgaDoPosto)
                return false;

            ACaminho = false;
            return true;
        }

        private void IrAoPosto(bool correndo)
        {
            if (correndo)
                Pessoa.Task.RunTo(_posto.Value, false, SemPrazo);
            else
                Pessoa.Task.GoTo(_posto.Value, SemPrazo);
        }

        /// <summary>"Mordomo, vida 85%, 4 metros, à direita".</summary>
        public string Descrever(Ped jogador)
        {
            string lugar = Pessoa.IsInVehicle() && jogador.IsInVehicle(Pessoa.CurrentVehicle)
                ? Texto.De("no seu veículo")
                : TextoDePosicao.NoChaoAte(Pessoa.Position);
            string situacao = ACaminho ? ", " + Texto.De("a caminho do posto")
                : Ordem == OrdemDoSeguranca.Ficar ? ", " + Texto.De("parado no posto")
                : Pessoa.IsInCombat ? ", " + Texto.De("em combate") : "";
            return Texto.De("{0}, vida {1}, {2}", Nome, Pessoas.Vida(Pessoa), lugar) + situacao;
        }

        private void AplicarEstilo() => _jeito.Aplicar(_estilo, Ordem == OrdemDoSeguranca.Seguir);

        private void AplicarDefesa() => Pessoa.BlockPermanentEvents = !_defende || SegurandoFogo;
    }
}

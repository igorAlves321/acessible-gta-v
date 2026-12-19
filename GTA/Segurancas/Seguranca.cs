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
        private const int SemPrazo = -1;
        private const int ColeteCheio = 100;

        private bool _defende = true;
        private Vector3? _posto;

        public Seguranca(Ped pessoa, int numero)
        {
            Pessoa = pessoa;
            Numero = numero;
        }

        public Ped Pessoa { get; }

        public int Numero { get; }

        public bool EhMordomo => Numero == NumeroDoMordomo;

        public string Nome => NomeDoNumero(Numero);

        public OrdemDoSeguranca Ordem { get; private set; }

        public VigiaDeAtraso Atraso { get; } = new VigiaDeAtraso();

        public bool Vivo => Pessoa.Exists() && !Pessoa.IsDead;

        public static string NomeDoNumero(int numero) => numero == NumeroDoMordomo
            ? Texto.De("Mordomo")
            : Texto.De("Segurança {0}", numero);

        public void Seguir()
        {
            Ordem = OrdemDoSeguranca.Seguir;
            _posto = null;
            Atraso.Zerar();
            AplicarDefesa();
            Pessoa.Task.ClearAll();

            int grupoDoJogador = Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player);
            Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, Pessoa, grupoDoJogador);
            Pessoa.NeverLeavesGroup = true;
        }

        /// <summary>Fica onde está. Se estiver num veículo, desce primeiro.</summary>
        public void Ficar()
        {
            Ordem = OrdemDoSeguranca.Ficar;
            _posto = null;
            Atraso.Zerar();
            Pessoa.LeaveGroup();

            if (Pessoa.IsInVehicle())
                Pessoa.Task.LeaveVehicle();
            else
                Pessoa.Task.ClearAll();
        }

        /// <summary>Sai do grupo e ignora tiro e susto, pra não largar o volante.</summary>
        public void EntrarEmServico()
        {
            Ordem = OrdemDoSeguranca.EmServico;
            _posto = null;
            Atraso.Zerar();
            Pessoa.LeaveGroup();
            Pessoa.BlockPermanentEvents = true;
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

        public void Curar()
        {
            Pessoa.Health = Pessoa.MaxHealth;
            Pessoa.Armor = ColeteCheio;
        }

        /// <summary>Quem mandou ficar volta pro posto depois de uma luta. Chame de vez em quando.</summary>
        public void ManterPosto()
        {
            if (Ordem != OrdemDoSeguranca.Ficar || Pessoa.IsInVehicle() || Pessoa.IsInCombat)
                return;

            _posto = _posto ?? Pessoa.Position;
            bool longe = Geometria.Distancia2D(Pessoa.Position, _posto.Value) > FolgaDoPosto;
            if (longe && !TarefaDoJogo.EstaAtiva(Pessoa, "SCRIPT_TASK_FOLLOW_NAV_MESH_TO_COORD"))
                Pessoa.Task.GoTo(_posto.Value, SemPrazo);
            else if (!longe && !TarefaDoJogo.EstaAtiva(Pessoa, "SCRIPT_TASK_STAND_STILL"))
                Pessoa.Task.StandStill(SemPrazo);
        }

        /// <summary>"Mordomo, vida 85%, 4 metros, à direita".</summary>
        public string Descrever(Ped jogador)
        {
            string lugar = Pessoa.IsInVehicle() && jogador.IsInVehicle(Pessoa.CurrentVehicle)
                ? Texto.De("no seu veículo")
                : TextoDePosicao.NoChaoAte(Pessoa.Position);
            string situacao = Ordem == OrdemDoSeguranca.Ficar ? ", " + Texto.De("parado no posto")
                : Pessoa.IsInCombat ? ", " + Texto.De("em combate") : "";
            return Texto.De("{0}, vida {1}, {2}", Nome, Pessoas.Vida(Pessoa), lugar) + situacao;
        }

        private void AplicarDefesa() => Pessoa.BlockPermanentEvents = !_defende;
    }
}

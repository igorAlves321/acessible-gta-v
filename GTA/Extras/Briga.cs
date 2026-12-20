using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Duas pessoas brigando por ordem do mod. Guarda o que elas eram antes, pra
    /// devolver tudo no fim.
    /// </summary>
    public sealed class Briga
    {
        // Atributo de combate 5 do jogo: briga em vez de fugir. Gente comum nasce sem ele.
        private const int SempreLutar = 5;

        // Atributo 12: atirar sem olhar, de trás da cobertura. Tiro de quem não aparece não dá pra
        // localizar, então fica desligado e não volta: a pessoa é da rua e logo some do mundo.
        private const int AtirarAsCegas = 12;

        // Valores de SET_PED_COMBAT_RANGE e SET_PED_COMBAT_MOVEMENT: de perto, e indo pra cima.
        private const int AlcancePerto = 0;
        private const int MovimentoAvancar = 2;

        private const int TempoDaFugaMs = 10000;

        private struct Antes
        {
            public Ped Pessoa;
            public RelationshipGroup GrupoDoMod;
            public RelationshipGroup GrupoOriginal;
            public int AlcanceOriginal;
            public int MovimentoOriginal;
        }

        private readonly Antes _um;
        private readonly Antes _outro;
        private readonly bool _empenhada;

        public Briga(Ped um, RelationshipGroup ladoDeUm, Ped outro, RelationshipGroup ladoDoOutro, bool empenhada)
        {
            _um = Guardar(um, ladoDeUm);
            _outro = Guardar(outro, ladoDoOutro);
            _empenhada = empenhada;
        }

        public Ped Um => _um.Pessoa;

        public Ped Outro => _outro.Pessoa;

        public int OrdenadaEm { get; private set; }

        public int Ordens { get; private set; }

        /// <summary>O jogador já ouviu sobre esta briga.</summary>
        public bool Avisada { get; set; }

        /// <summary>O jogo confirma que pelo menos um está atacando o outro.</summary>
        public bool Acontecendo => Um.IsInCombatAgainst(Outro) || Outro.IsInCombatAgainst(Um);

        /// <summary>Alguém morreu ou sumiu do mundo.</summary>
        public bool Acabou => Um.IsDead || Outro.IsDead;

        public void Preparar()
        {
            Preparar(_um, _empenhada);
            Preparar(_outro, _empenhada);
        }

        public void MandarBrigar(int agora)
        {
            OrdenadaEm = agora;
            Ordens++;
            Um.Task.FightAgainst(Outro);
            Outro.Task.FightAgainst(Um);
        }

        public void Desfazer()
        {
            Devolver(_um, _empenhada);
            Devolver(_outro, _empenhada);
        }

        /// <summary>Faz a pessoa largar tudo e se afastar do jogador. Chame depois de Desfazer.</summary>
        public static void Afastar(Ped pessoa, Ped jogador)
        {
            if (!pessoa.Exists() || pessoa.IsDead || pessoa.IsPersistent)
                return;

            pessoa.Task.ClearAllImmediately();
            pessoa.Task.FleeFrom(jogador, TempoDaFugaMs);
        }

        private static Antes Guardar(Ped pessoa, RelationshipGroup grupoDoMod)
        {
            return new Antes
            {
                Pessoa = pessoa,
                GrupoDoMod = grupoDoMod,
                GrupoOriginal = pessoa.RelationshipGroup,
                AlcanceOriginal = Function.Call<int>(Hash.GET_PED_COMBAT_RANGE, pessoa),
                MovimentoOriginal = Function.Call<int>(Hash.GET_PED_COMBAT_MOVEMENT, pessoa),
            };
        }

        private static void Preparar(Antes antes, bool empenhada)
        {
            antes.Pessoa.RelationshipGroup = antes.GrupoDoMod;
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, antes.Pessoa, SempreLutar, true);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, antes.Pessoa, AtirarAsCegas, false);
            if (empenhada)
            {
                Function.Call(Hash.SET_PED_COMBAT_RANGE, antes.Pessoa, AlcancePerto);
                Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, antes.Pessoa, MovimentoAvancar);
            }

            // Sem isso, quem leva o primeiro soco foge, e o susto com outra coisa acaba com a briga.
            antes.Pessoa.BlockPermanentEvents = true;
        }

        private static void Devolver(Antes antes, bool empenhada)
        {
            Ped pessoa = antes.Pessoa;

            // Outro script mudou o grupo: a pessoa já não é do tumulto.
            if (!pessoa.Exists() || pessoa.RelationshipGroup != antes.GrupoDoMod)
                return;

            pessoa.RelationshipGroup = antes.GrupoOriginal;
            if (pessoa.IsDead)
                return;

            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, pessoa, SempreLutar, false);
            pessoa.BlockPermanentEvents = false;
            if (empenhada)
            {
                Function.Call(Hash.SET_PED_COMBAT_RANGE, pessoa, antes.AlcanceOriginal);
                Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, pessoa, antes.MovimentoOriginal);
            }

            // Se uma missão pegou a pessoa no meio, a tarefa de agora é da missão.
            if (!pessoa.IsPersistent)
                pessoa.Task.ClearAll();
        }
    }
}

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

        private const int TempoDaFugaMs = 10000;

        private struct Antes
        {
            public Ped Pessoa;
            public RelationshipGroup GrupoDoMod;
            public RelationshipGroup GrupoOriginal;
        }

        private readonly Antes _um;
        private readonly Antes _outro;

        public Briga(Ped um, RelationshipGroup ladoDeUm, Ped outro, RelationshipGroup ladoDoOutro)
        {
            _um = new Antes { Pessoa = um, GrupoDoMod = ladoDeUm, GrupoOriginal = um.RelationshipGroup };
            _outro = new Antes { Pessoa = outro, GrupoDoMod = ladoDoOutro, GrupoOriginal = outro.RelationshipGroup };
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
            Preparar(_um);
            Preparar(_outro);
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
            Devolver(_um);
            Devolver(_outro);
        }

        /// <summary>Faz a pessoa largar tudo e se afastar do jogador. Chame depois de Desfazer.</summary>
        public static void Afastar(Ped pessoa, Ped jogador)
        {
            if (!pessoa.Exists() || pessoa.IsDead || pessoa.IsPersistent)
                return;

            pessoa.Task.ClearAllImmediately();
            pessoa.Task.FleeFrom(jogador, TempoDaFugaMs);
        }

        private static void Preparar(Antes antes)
        {
            antes.Pessoa.RelationshipGroup = antes.GrupoDoMod;
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, antes.Pessoa, SempreLutar, true);

            // Sem isso, quem leva o primeiro soco foge, e o susto com outra coisa acaba com a briga.
            antes.Pessoa.BlockPermanentEvents = true;
        }

        private static void Devolver(Antes antes)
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

            // Se uma missão pegou a pessoa no meio, a tarefa de agora é da missão.
            if (!pessoa.IsPersistent)
                pessoa.Task.ClearAll();
        }
    }
}

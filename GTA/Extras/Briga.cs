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

        // Atributo 46: encarar quem tem arma mesmo de mãos vazias. Sem ele, o desarmado que
        // briga com alguém armado foge, e a briga que o mod anunciou some na hora.
        private const int EncararArmado = 46;

        // Atributo 12: disparar escondido atrás de uma cobertura. O tumulto é briga de rua, não
        // tiroteio: desligado, quem tem arma precisa aparecer pra usar, e a briga fica de frente.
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

        /// <summary>Faz a pessoa largar tudo e se afastar de alguém. Chame depois de Desfazer.</summary>
        public static void Afastar(Ped pessoa, Ped deQuem)
        {
            if (!pessoa.Exists() || pessoa.IsDead || pessoa.IsPersistent)
                return;

            pessoa.Task.ClearAllImmediately();
            pessoa.Task.FleeFrom(deQuem, TempoDaFugaMs);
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
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, antes.Pessoa, EncararArmado, true);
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

            // O jogo não deixa ler os atributos de combate, então eles voltam pro que a gente comum
            // tem de fábrica (encarar armado também sai desligado, que é o que o mod supõe ser o
            // comum). Gangue e polícia podem sair diferentes de como nasceram (sem lutar sempre,
            // sem encarar armado, e sem disparar escondido, que nunca é religado). Aceito: são da
            // rua, logo somem do mundo, e o pior que fica é alguém fugindo de briga ou atirando
            // menos às escondidas.
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, pessoa, SempreLutar, false);
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, pessoa, EncararArmado, false);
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

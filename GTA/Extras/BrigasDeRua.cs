using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>As brigas em andamento: forma duplas, repõe as que acabam e devolve todo mundo no fim.</summary>
    public sealed class BrigasDeRua
    {
        private const float DistanciaParaLargar = 90f;

        /// <summary>Tempo que uma ordem tem pra virar briga de verdade.</summary>
        private const int EsperaPelaBrigaMs = 5000;

        private const int OrdensAteDesistir = 3;

        /// <summary>Poucas por rodada, pra não pesar num frame só.</summary>
        private const int BrigasNovasPorRodada = 2;

        private const string NomeDeUmLado = "GTAACESSIVEL_TUMULTO_A";
        private const string NomeDoOutroLado = "GTAACESSIVEL_TUMULTO_B";

        private readonly List<Briga> _brigas = new List<Briga>();

        /// <summary>Quem não quis brigar, ou se virou contra o jogador, não entra de novo.</summary>
        private readonly HashSet<int> _recusados = new HashSet<int>();

        /// <summary>Quem morreu numa briga do tumulto. Guardado pelo handle, porque o corpo some do mundo.</summary>
        private readonly HashSet<int> _caidos = new HashSet<int>();

        private RelationshipGroup _umLado;
        private RelationshipGroup _outroLado;
        private bool _temLados;

        /// <summary>Quem a última rodada achou que podia brigar e ainda está de fora.</summary>
        public List<Ped> Disponiveis { get; private set; } = new List<Ped>();

        public IEnumerable<Briga> Acontecendo => _brigas.Where(b => !b.Acabou && b.Acontecendo);

        /// <summary>Quantos morreram nas brigas desde o começo do tumulto.</summary>
        public int Caidos => _caidos.Count;

        public void Comecar(Ped jogador)
        {
            _umLado = World.AddRelationshipGroup(NomeDeUmLado);
            _outroLado = World.AddRelationshipGroup(NomeDoOutroLado);
            _temLados = true;

            _umLado.SetRelationshipBetweenGroups(_outroLado, Relationship.Hate, true);

            // O valor 2 do jogo é "ignora": nem amigo, nem inimigo do jogador.
            _umLado.SetRelationshipBetweenGroups(jogador.RelationshipGroup, Relationship.Like, true);
            _outroLado.SetRelationshipBetweenGroups(jogador.RelationshipGroup, Relationship.Like, true);
        }

        /// <summary>Encerra o que acabou, insiste no que não começou e abre brigas até o máximo.</summary>
        public void Manter(Ped jogador, QuemBriga quem, IntensidadeDoTumulto intensidade, int maximo, int agora)
        {
            foreach (Briga briga in _brigas.ToList())
                Conferir(briga, jogador, agora);

            Disponiveis = EscolhaDeBrigoes.Disponiveis(jogador, quem);
            Disponiveis.RemoveAll(p => _recusados.Contains(p.Handle) || EstaNumaBriga(p));

            int novas = Math.Min(BrigasNovasPorRodada, maximo - _brigas.Count);
            for (int i = 0; i < novas; i++)
            {
                if (!EscolhaDeBrigoes.TirarDupla(Disponiveis, out Ped um, out Ped outro))
                    return;

                Abrir(um, outro, intensidade == IntensidadeDoTumulto.Empenhada, agora);
            }
        }

        /// <summary>Quem do tumulto está atacando o jogador, ou null.</summary>
        public Ped QuemAtaca(Ped jogador)
        {
            foreach (Briga briga in _brigas)
            {
                if (Ataca(briga.Um, jogador))
                    return briga.Um;
                if (Ataca(briga.Outro, jogador))
                    return briga.Outro;
            }

            return null;
        }

        /// <summary>Tira a pessoa de vez, acaba com a briga dela e a faz se afastar do jogador.</summary>
        public void Expulsar(Ped pessoa, Ped jogador)
        {
            Tirar(pessoa);
            Briga.Afastar(pessoa, jogador);
        }

        /// <summary>Acaba com as brigas contra a polícia, e quem brigava foge do policial. Devolve quantas acabaram.</summary>
        public int SoltarPolicia()
        {
            int soltas = 0;
            foreach (Briga briga in _brigas.ToList())
            {
                if (briga.Acabou)
                    continue;

                Ped policial = Pessoas.EhDaLei(briga.Um) ? briga.Um : Pessoas.EhDaLei(briga.Outro) ? briga.Outro : null;
                if (policial == null)
                    continue;

                Fechar(briga);
                Briga.Afastar(policial == briga.Um ? briga.Outro : briga.Um, policial);
                soltas++;
            }

            return soltas;
        }

        /// <summary>Tira a pessoa de vez e acaba com a briga dela, devolvendo os dois ao que eram.</summary>
        public void Tirar(Ped pessoa)
        {
            _recusados.Add(pessoa.Handle);
            Fechar(_brigas.First(b => b.Um == pessoa || b.Outro == pessoa));
        }

        public void Desfazer()
        {
            while (_brigas.Count > 0)
                FecharSemParar(_brigas[_brigas.Count - 1]);

            _recusados.Clear();
            _caidos.Clear();
            Disponiveis.Clear();
            if (!_temLados)
                return;

            _temLados = false;
            _umLado.Remove();
            _outroLado.Remove();
        }

        private void Abrir(Ped um, Ped outro, bool empenhada, int agora)
        {
            var briga = new Briga(um, _umLado, outro, _outroLado, empenhada);

            // Entra na lista antes de mexer nas pessoas, pra ser desfeita mesmo se der erro no meio.
            _brigas.Add(briga);
            briga.Preparar();
            briga.MandarBrigar(agora);
        }

        private void Conferir(Briga briga, Ped jogador, int agora)
        {
            if (briga.Acabou || EstaLonge(briga.Um, jogador) || EstaLonge(briga.Outro, jogador))
            {
                AnotarCaidos(briga);
                Fechar(briga);
                return;
            }

            if (briga.Acontecendo || agora - briga.OrdenadaEm < EsperaPelaBrigaMs)
                return;

            if (briga.Ordens < OrdensAteDesistir)
            {
                briga.MandarBrigar(agora);
                return;
            }

            _recusados.Add(briga.Um.Handle);
            _recusados.Add(briga.Outro.Handle);
            Log.Info("Tumulto: uma dupla não brigou depois de " + OrdensAteDesistir + " ordens.");
            Fechar(briga);
        }

        /// <summary>IsDead também vale pra quem só sumiu do mundo: só conta quem ainda está lá, morto.</summary>
        private void AnotarCaidos(Briga briga)
        {
            foreach (Ped pessoa in new[] { briga.Um, briga.Outro })
            {
                if (pessoa.Exists() && pessoa.IsDead)
                    _caidos.Add(pessoa.Handle);
            }
        }

        private void Fechar(Briga briga)
        {
            _brigas.Remove(briga);
            briga.Desfazer();
        }

        /// <summary>No fim, o erro com uma dupla não pode deixar as outras brigando.</summary>
        private void FecharSemParar(Briga briga)
        {
            try
            {
                Fechar(briga);
            }
            catch (Exception ex)
            {
                Log.Erro("Erro ao desfazer uma briga do tumulto.", ex);
            }
        }

        public bool EstaNumaBriga(Ped pessoa) => _brigas.Any(b => b.Um == pessoa || b.Outro == pessoa);

        private static bool Ataca(Ped pessoa, Ped jogador) => !pessoa.IsDead && pessoa.IsInCombatAgainst(jogador);

        private static bool EstaLonge(Ped pessoa, Ped jogador)
        {
            return pessoa.Position.DistanceTo(jogador.Position) > DistanciaParaLargar;
        }
    }
}

using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Como chamar uma pessoa na fala: pelo nome, se é alguém da história, ou pelo
    /// tipo (Homem, Mulher, Policial...). Cada personagem da história tem um modelo
    /// no jogo e outro nas cenas, e os dois dão o mesmo nome.
    /// </summary>
    public static class NomeDePessoa
    {
        // Valores de GET_PED_TYPE.
        private const int TipoPolicial = 6;
        private const int TipoParamedico = 20;
        private const int TipoBombeiro = 21;
        private const int TipoSwat = 27;
        private const int TipoSoldado = 29;

        // Só quem tem certeza do nome. Um nome trocado é pior que "Homem".
        private static readonly Dictionary<PedHash, string> DaHistoria = Juntar(
            ("Michael", new[] { PedHash.Michael }),
            ("Franklin", new[] { PedHash.Franklin }),
            ("Trevor", new[] { PedHash.Trevor }),
            ("Amanda", new[] { PedHash.AmandaTownley, PedHash.AmandaTownleyCutscene }),
            ("Jimmy", new[] { PedHash.JimmyDisanto, PedHash.JimmyDiSanto2, PedHash.JimmyDisantoCutscene, PedHash.JimmyDiSanto2Cutscene }),
            ("Tracey", new[] { PedHash.TracyDisanto, PedHash.TracyDisantoCutscene }),
            ("Lamar", new[] { PedHash.LamarDavis, PedHash.LamarDavis02, PedHash.LamarDavisCutscene, PedHash.LamarDavis02Cutscene }),
            ("Lester", new[] { PedHash.LesterCrest, PedHash.LesterCrest2, PedHash.LesterCrest3, PedHash.LesterCrestCutscene, PedHash.LesterCrest2Cutscene, PedHash.LesterCrest3Cutscene }),
            ("Ron", new[] { PedHash.NervousRon, PedHash.NervousRon2, PedHash.NervousRonCutscene, PedHash.NervousRon2Cutscene }),
            ("Wade", new[] { PedHash.Wade, PedHash.WadeCutscene }),
            ("Floyd", new[] { PedHash.Floyd, PedHash.FloydCutscene }),
            ("Denise", new[] { PedHash.Denise, PedHash.DeniseCutscene }),
            ("Simeon", new[] { PedHash.SiemonYetarian, PedHash.SiemonYetarianCutscene }),
            ("Stretch", new[] { PedHash.Stretch, PedHash.StretchCutscene }),
            ("Tanisha", new[] { PedHash.Tanisha, PedHash.TanishaCutscene }),
            ("Chop", new[] { PedHash.Chop }),
            ("Dave Norton", new[] { PedHash.DaveNorton, PedHash.DaveNortonCutscene }),
            ("Steve Haines", new[] { PedHash.SteveHains, PedHash.SteveHainsCutscene }),
            ("Andreas Sanchez", new[] { PedHash.Andreas, PedHash.AndreasCutscene }),
            ("Devin Weston", new[] { PedHash.Devin, PedHash.DevinCutscene }),
            ("Molly", new[] { PedHash.Molly, PedHash.MollyCutscene }),
            ("Martin Madrazo", new[] { PedHash.MartinMadrazoCutscene }),
            ("Patricia", new[] { PedHash.Patricia, PedHash.PatriciaCutscene }),
            ("Dr. Friedlander", new[] { PedHash.DrFriedlander, PedHash.DrFriedlanderCutscene }),
            ("Fabien", new[] { PedHash.Fabien, PedHash.FabienCutscene }),
            ("Solomon", new[] { PedHash.Solomon, PedHash.SolomonCutscene }),
            ("Wei Cheng", new[] { PedHash.WeiCheng, PedHash.WeiChengCutscene }),
            ("Tao Cheng", new[] { PedHash.TaoCheng, PedHash.TaoChengCutscene }),
            ("Brad", new[] { PedHash.Brad, PedHash.BradCutscene }),
            ("Lazlow", new[] { PedHash.Lazlow, PedHash.LazlowCutscene }),
            ("Cris Formage", new[] { PedHash.CrisFormage, PedHash.CrisFormageCutscene }));

        /// <summary>Nome de quem é da história, ou null.</summary>
        public static string DaHistoriaOuNulo(Ped pessoa) =>
            DaHistoria.TryGetValue((PedHash)pessoa.Model.Hash, out string nome) ? nome : null;

        /// <summary>O nome, se é da história; senão o tipo, já traduzido.</summary>
        public static string De(Ped pessoa)
        {
            string nome = DaHistoriaOuNulo(pessoa);
            if (nome != null)
                return nome;

            Model modelo = pessoa.Model;
            if (modelo.IsAnimalPed)
                return Texto.De("Animal");

            switch (Function.Call<int>(Hash.GET_PED_TYPE, pessoa))
            {
                case TipoPolicial:
                case TipoSwat: return Texto.De("Policial");
                case TipoParamedico: return Texto.De("Paramédico");
                case TipoBombeiro: return Texto.De("Bombeiro");
                case TipoSoldado: return Texto.De("Soldado");
            }

            if (modelo.IsFemalePed)
                return Texto.De("Mulher");
            if (modelo.IsMalePed)
                return Texto.De("Homem");
            return Texto.De("Pessoa");
        }

        private static Dictionary<PedHash, string> Juntar(params (string Nome, PedHash[] Modelos)[] personagens)
        {
            var nomes = new Dictionary<PedHash, string>();
            foreach (var (nome, modelos) in personagens)
                foreach (PedHash modelo in modelos)
                    nomes[modelo] = nome;
            return nomes;
        }
    }
}

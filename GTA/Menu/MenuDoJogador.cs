using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Estado do personagem: vida, colete, polícia, arma, dinheiro.</summary>
    public static class MenuDoJogador
    {
        private static Ped Eu => Game.Player.Character;

        public static MenuFalado Criar() => new MenuFalado("Jogador",
            new ItemDeMenu("Vida", () => Pessoas.Vida(Eu)),
            new ItemDeMenu("Colete", Colete),
            new ItemDeMenu("Procurado", Procurado),
            new ItemDeMenu("Arma", () => Armas.Nome(Eu.Weapons.Current)),
            new ItemDeMenu("Munição", () => Armas.Municao(Eu.Weapons.Current)),
            new ItemDeMenu("Situação", Situacao),
            new ItemDeMenu("Dinheiro", () => Game.Player.Money.ToString("N0", Idioma.PtBr) + " dólares"));

        private static string Colete()
        {
            return Eu.Armor <= 0 ? "sem colete" : Numeros.Porcentagem(Eu.Armor, Game.Player.MaxArmor);
        }

        private static string Procurado()
        {
            int estrelas = Game.Player.WantedLevel;
            if (estrelas <= 0)
                return "não";

            string texto = Estrelas(estrelas);
            bool despistou = Function.Call<bool>(Hash.ARE_PLAYER_STARS_GREYED_OUT, Game.Player);
            return despistou ? texto + ", a polícia perdeu você de vista" : texto;
        }

        /// <summary>"nenhuma estrela", "1 estrela", "3 estrelas".</summary>
        public static string Estrelas(int quantas)
        {
            if (quantas <= 0)
                return "nenhuma estrela";
            return quantas == 1 ? "1 estrela" : quantas + " estrelas";
        }

        private static string Situacao()
        {
            string fogo = Eu.IsOnFire ? "pegando fogo, " : "";
            return fogo + OndeOuComoEsta();
        }

        private static string OndeOuComoEsta()
        {
            Ped eu = Eu;
            if (eu.IsDead)
                return "morto";
            if (eu.IsInVehicle())
                return "no veículo";
            if (eu.ParachuteState == ParachuteState.Deploying || eu.ParachuteState == ParachuteState.Gliding)
                return "de paraquedas aberto";
            if (eu.IsInParachuteFreeFall || eu.IsFalling)
                return "caindo";
            if (eu.IsSwimmingUnderWater)
                return "debaixo d'água";
            if (eu.IsSwimming)
                return "nadando";
            if (eu.IsClimbing)
                return "escalando";
            if (eu.IsInCover)
                return "em cobertura";

            return Corpo.EmInterior(eu) ? "a pé, em lugar fechado" : "a pé, na rua";
        }
    }
}

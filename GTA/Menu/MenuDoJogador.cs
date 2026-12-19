using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Estado do personagem: vida, colete, polícia, arma, dinheiro.</summary>
    public static class MenuDoJogador
    {
        // No GTA V o personagem morre com a vida em 100, não em 0.
        private const int VidaDeQuemMorreu = 100;

        private static Ped Eu => Game.Player.Character;

        public static MenuFalado Criar() => new MenuFalado("Jogador",
            new ItemDeMenu("Vida", Vida),
            new ItemDeMenu("Colete", Colete),
            new ItemDeMenu("Procurado", Procurado),
            new ItemDeMenu("Arma", Arma),
            new ItemDeMenu("Munição", Municao),
            new ItemDeMenu("Situação", Situacao),
            new ItemDeMenu("Dinheiro", () => Game.Player.Money.ToString("N0", Idioma.PtBr) + " dólares"));

        private static string Vida()
        {
            return Eu.IsDead
                ? "morto"
                : Numeros.Porcentagem(Eu.Health - VidaDeQuemMorreu, Eu.MaxHealth - VidaDeQuemMorreu);
        }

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

        private static string Arma()
        {
            Weapon arma = Eu.Weapons.Current;
            return arma.Group == WeaponGroup.Unarmed
                ? "desarmado"
                : TextoDoJogo.Ler(() => arma.LocalizedName) ?? "sem nome no jogo";
        }

        private static string Municao()
        {
            Weapon arma = Eu.Weapons.Current;
            switch (arma.Group)
            {
                case WeaponGroup.Unarmed:
                case WeaponGroup.Melee:
                    return "esta arma não usa";
                case WeaponGroup.Thrown:
                    return arma.Ammo.ToString();
                default:
                    // Ammo é o total, contando o que já está no pente.
                    int noPente = arma.AmmoInClip;
                    return noPente + " no pente, " + System.Math.Max(0, arma.Ammo - noPente) + " de reserva";
            }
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

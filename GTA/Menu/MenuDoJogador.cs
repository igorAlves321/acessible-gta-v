using System;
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
            OpcaoSalva.Criar("Avisar procurado", () => Configuracao.Atual.AvisosDoMundo.AvisarProcurado,
                valor => Configuracao.Atual.AvisosDoMundo.AvisarProcurado = valor),
            new ItemDeMenu("Arma", () => Armas.Nome(Eu.Weapons.Current)),
            new ItemDeMenu("Munição", () => Armas.Municao(Eu.Weapons.Current)),
            new ItemDeMenu("Situação", Situacao),
            new ItemDeMenu("Ar debaixo d'água", ArDebaixoDagua),
            new ItemDeMenu("Habilidade especial", HabilidadeEspecial),
            new ItemDeMenu("Dinheiro", Dinheiro));

        /// <summary>"12.500 dólares".</summary>
        public static string Dinheiro() =>
            Texto.De("{0} dólares", Game.Player.Money.ToString("N0", Idioma.Cultura));

        private static string Colete()
        {
            return Eu.Armor <= 0 ? Texto.De("sem colete") : Numeros.Porcentagem(Eu.Armor, Game.Player.MaxArmor);
        }

        /// <summary>"não", "2 estrelas" ou "2 estrelas, a polícia perdeu você de vista". O aviso de procurado fala o mesmo.</summary>
        internal static string Procurado()
        {
            int estrelas = Game.Player.WantedLevel;
            if (estrelas <= 0)
                return Texto.De("não");

            string texto = Estrelas(estrelas);
            bool despistou = Function.Call<bool>(Hash.ARE_PLAYER_STARS_GREYED_OUT, Game.Player);
            if (!despistou)
                return texto;

            // Quase sumindo já quer dizer que a polícia perdeu você de vista: as duas juntas ficam longas.
            bool quaseSumindo = Function.Call<bool>(Hash.ARE_PLAYER_FLASHING_STARS_ABOUT_TO_DROP, Game.Player);
            return texto + ", " + (quaseSumindo ? Texto.De("quase sumindo") : Texto.De("a polícia perdeu você de vista"));
        }

        /// <summary>
        /// Quantos segundos de ar ainda restam antes de começar a perder vida. Fora
        /// d'água o jogo devolve o fôlego cheio, que não diz nada.
        /// </summary>
        private static string ArDebaixoDagua()
        {
            if (!Eu.IsSwimmingUnderWater)
                return Texto.De("você não está mergulhado");

            float segundos = Game.Player.RemainingUnderwaterTime;
            if (segundos <= 0f)
                return Texto.De("acabou, perdendo vida");

            int inteiros = (int)Math.Ceiling(segundos);
            return inteiros == 1 ? Texto.De("1 segundo") : Texto.De("{0} segundos", inteiros);
        }

        /// <summary>O jogo não diz quanto a barra tem, só se está cheia ou em uso.</summary>
        private static string HabilidadeEspecial()
        {
            Player jogador = Game.Player;
            if (!jogador.IsSpecialAbilityEnabled)
                return Texto.De("indisponível agora");
            if (jogador.IsSpecialAbilityActive)
                return Texto.De("em uso");

            // O segundo argumento é sempre 0 no modo história.
            bool cheia = Function.Call<bool>(Hash.IS_SPECIAL_ABILITY_METER_FULL, jogador, 0);
            return cheia ? Texto.De("cheia") : Texto.De("ainda não está cheia");
        }

        /// <summary>"nenhuma estrela", "1 estrela", "3 estrelas".</summary>
        public static string Estrelas(int quantas)
        {
            if (quantas <= 0)
                return Texto.De("nenhuma estrela");
            return quantas == 1 ? Texto.De("1 estrela") : Texto.De("{0} estrelas", quantas);
        }

        private static string Situacao()
        {
            string fogo = Eu.IsOnFire ? Texto.De("pegando fogo") + ", " : "";
            return fogo + OndeOuComoEsta();
        }

        private static string OndeOuComoEsta()
        {
            Ped eu = Eu;
            if (eu.IsDead)
                return Texto.De("morto");
            if (eu.IsInVehicle())
                return Texto.De("no veículo");
            if (eu.ParachuteState == ParachuteState.Deploying || eu.ParachuteState == ParachuteState.Gliding)
                return Texto.De("de paraquedas aberto");
            if (eu.IsInParachuteFreeFall || eu.IsFalling)
                return Texto.De("caindo");
            if (eu.IsSwimmingUnderWater)
                return Texto.De("debaixo d'água");
            if (eu.IsSwimming)
                return Texto.De("nadando");
            if (eu.IsClimbing)
                return Texto.De("escalando");
            if (eu.IsInCover)
                return Texto.De("em cobertura");

            return Corpo.EmInterior(eu) ? Texto.De("a pé, em lugar fechado") : Texto.De("a pé, na rua");
        }
    }
}

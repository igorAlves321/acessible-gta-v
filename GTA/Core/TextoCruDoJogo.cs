using System.Text.RegularExpressions;

namespace GtaAcessivel
{
    /// <summary>
    /// O texto cru que o jogo põe na legenda e na caixa de ajuda, com os códigos de
    /// cor, quebra e botão no meio.
    ///
    /// Objetivo e diálogo saem no mesmo lugar da tela. A regra pra separar: fala de
    /// personagem vem marcada com "~z~" (é o que faz ela sumir com as legendas
    /// desligadas); objetivo vem com uma cor no meio, no nome do alvo ou do lugar.
    /// Sem marca nenhuma, é diálogo.
    /// </summary>
    /// <summary>A cor do nome do alvo num objetivo, que é a cor do marcador dele no mapa.</summary>
    internal enum CorDoObjetivo { Nenhuma, Amarelo, Azul, Vermelho, Verde }

    internal static class TextoCruDoJogo
    {
        private const string MarcaDeDialogo = "~z~";

        // Amarelo, azul, verde, vermelho, laranja e roxo, ou uma cor em HTML.
        private static readonly Regex Cor =
            new Regex("~[ybgrop]~|~HUD_COLOUR_|<font[^>]*color", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex Botao = new Regex("~(INPUT[^~]*)~", RegexOptions.Compiled);
        private static readonly Regex Quebra = new Regex("~n~|<br\\s*/?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Codigo = new Regex("~[^~]*~|<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Espacos = new Regex("\\s+", RegexOptions.Compiled);

        // A primeira cor do texto: nos objetivos, é a do alvo ("Vá até ~y~Lamar~s~").
        private static readonly Regex CorDoAlvo =
            new Regex("~([ybrg])~|~HUD_COLOUR_(YELLOW|BLUE|RED|GREEN)[^~]*~", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // O verbo do objetivo, nos idiomas do mod: "Mire nos reféns" é só mirar.
        private static readonly Regex OrdemDeMirar =
            new Regex("^(mire|aponte|aim|apunta)\\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex OrdemDeAtirar =
            new Regex("\\b(atir|(mate|matem|matar|mata)\\b|elimin|destru|derrub|shoot|fire|kill|destroy|dispar)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex OrdemDeSeguir =
            new Regex("^(siga|acompanhe|follow|sigue|acompaña)\\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // "Pegue a moto", "Steal the car", "Consigue el coche".
        private static readonly Regex OrdemDePegar =
            new Regex("^(pegue|roube|recupere|tome|consiga|get|steal|take|grab|recover|coge|roba|consigue|recupera)\\b",
                RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Corrida, perseguição, fuga ou prazo: quem joga segura o botão de correr ("Persiga o Ballas", "Race Jimmy to the pier").
        private static readonly Regex OrdemDePressa =
            new Regex("\\b(persig|perseg|alcanc|corr[ae]\\b|corrida|fuj|fug[ai]r?\\b|escap|despist|depressa|r[aá]pido|antes (que|de|do|da)\\b|venç|"
                + "chase|catch|race|run\\b|escape|flee|get away|lose (the|them|him|her)\\b|hurry|quick|before|beat|outrun|"
                + "carrera|huy|alcanza|pierde|date prisa)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // "Vença a corrida", "Win the race", "Race Lamar". Perseguir alguém não conta: ali é ficar atrás.
        private static readonly Regex OrdemDeCorrida =
            new Regex("\\b(corrida|race|carrera)\\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // "Despiste a polícia", "Lose the cops", "Pierde a la policía".
        private static readonly Regex OrdemDeDespistar =
            new Regex("\\b(despist|perca|fuj|fug|escap|livre-se|lose|evade|flee|get away|pierde|huy)\\w*\\b.*\\b(pol[ií]ci|tiras|cops|police|law|wanted)",
                RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex OrdemDeProteger =
            new Regex("~INPUT_COVER~|\\b(proteja|prote[cç]|cubra-se|take cover|get (in|to|into) cover|c[uú]br[ea]te)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // A ajuda "Pressione RB de novo para sair da cobertura" traz o mesmo botão.
        private static readonly Regex OrdemDeSairDaProtecao =
            new Regex("\\b(sair|saia|leave|exit|salir)\\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>O texto manda se proteger: pelo verbo ou pelo botão da proteção.</summary>
        public static bool MandaProteger(string cru) =>
            OrdemDeProteger.IsMatch(cru ?? "") && !OrdemDeSairDaProtecao.IsMatch(cru);

        /// <summary>O objetivo manda mirar e não fala em atirar.</summary>
        public static bool MandaSoMirar(string cru)
        {
            string texto = Limpar(cru);
            return OrdemDeMirar.IsMatch(texto) && !OrdemDeAtirar.IsMatch(texto);
        }

        public static bool MandaDespistarAPolicia(string cru) => OrdemDeDespistar.IsMatch(Limpar(cru));

        public static bool MandaSeguir(string cru) => OrdemDeSeguir.IsMatch(Limpar(cru));

        /// <summary>O objetivo manda pegar algo, como um veículo.</summary>
        public static bool MandaPegar(string cru) => OrdemDePegar.IsMatch(Limpar(cru));

        public static bool MandaAtirar(string cru) => OrdemDeAtirar.IsMatch(Limpar(cru));

        /// <summary>O objetivo pede pressa: correr, perseguir, fugir ou chegar antes de alguém ou do prazo.</summary>
        public static bool PedePressa(string cru) => OrdemDePressa.IsMatch(Limpar(cru));

        /// <summary>O objetivo é ganhar uma corrida: passar na frente, e não só seguir.</summary>
        public static bool MandaVencerCorrida(string cru) => OrdemDeCorrida.IsMatch(Limpar(cru));

        public static bool EhObjetivo(string cru) => !cru.Contains(MarcaDeDialogo) && Cor.IsMatch(cru);

        /// <summary>A cor do alvo de um objetivo, ou Nenhuma se o texto não pinta nada com as cores dos marcadores.</summary>
        public static CorDoObjetivo CorDoAlvoDoObjetivo(string cru)
        {
            Match cor = CorDoAlvo.Match(cru ?? "");
            if (!cor.Success)
                return CorDoObjetivo.Nenhuma;

            string nome = (cor.Groups[1].Success ? cor.Groups[1].Value : cor.Groups[2].Value).ToLowerInvariant();
            switch (nome[0])
            {
                case 'y': return CorDoObjetivo.Amarelo;
                case 'b': return CorDoObjetivo.Azul;
                case 'r': return CorDoObjetivo.Vermelho;
                default: return CorDoObjetivo.Verde;
            }
        }

        /// <summary>
        /// Sem códigos, pronto pra falar. Cada botão vira a tecla que está nele ("Aperte E")
        /// ou, no controle, o botão ("Aperte RB"); "(uma tecla)" quando o mod não sabe qual. Pode voltar vazio.
        /// </summary>
        public static string Limpar(string cru)
        {
            string comTeclas = Botao.Replace(cru, botao =>
                " " + (TeclaDoJogo.DoBotaoNoTexto(botao.Groups[1].Value) ?? Texto.De("(uma tecla)")) + " ");
            return Espacos.Replace(Codigo.Replace(Quebra.Replace(comTeclas, " "), ""), " ").Trim();
        }
    }
}

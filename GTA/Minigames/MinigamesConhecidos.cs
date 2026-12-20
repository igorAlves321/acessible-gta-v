namespace GtaAcessivel
{
    /// <summary>
    /// Os minigames das missões da história que o jogo só mostra na tela. Minigame
    /// novo é uma linha aqui.
    ///
    /// Os nomes dos scripts vêm do missions.xml do jogo (lista pública em
    /// gist.github.com/Lucas7yoshi/eb0cb922575c2d16732670e790312ca3). Como cada
    /// minigame funciona veio dos guias de medalha de ouro do PowerPyx e da página
    /// Hacking do gta.wiki, contado com as nossas palavras. A explicação só diz o
    /// que os guias confirmam: o resto a caixa de ajuda do jogo já diz, com a tecla.
    /// </summary>
    internal static class MinigamesConhecidos
    {
        public static readonly MinigameDaHistoria[] Todos =
        {
            new MinigameDaHistoria("ioga",
                "Ioga: são três posturas, cada uma em vários passos. Em cada passo, segure os dois analógicos " +
                "nas direções que a tela mostra. Depois segure os dois gatilhos pra inspirar até o círculo encher, " +
                "e solte só os gatilhos pra expirar, mantendo os analógicos. As direções são só desenhadas na tela " +
                "e o mod não consegue ler. O eco dos analógicos diz pra onde cada um aponta, pra você procurar.",
                "family5"),

            new MinigameDaHistoria("tortura",
                "Tortura: em cada sessão o Trevor escolhe uma ferramenta, e a caixa de ajuda diz o que fazer. " +
                "No alicate, gire o analógico pra arrancar o dente, rápido, pra não forçar o coração. " +
                "Na água e no choque, pare assim que o Steve Haines falar, senão o coração para. " +
                "O eco dos analógicos ajuda a saber se o giro está andando.",
                "fbi3"),

            new MinigameDaHistoria("estúdio de tatuagem",
                "Estúdio de tatuagem: os guias só dizem pra seguir o que a tela pede. O mod lê as caixas de ajuda " +
                "com a tecla de cada uma. Se aparecer um pedido de analógico, o eco dos analógicos ajuda.",
                "family6"),

            new MinigameDaHistoria("janelas do computador",
                "Janelas do computador: a área de trabalho enche de janelas de propaganda. Leve o cursor até o X " +
                "no canto de cima, à direita, de cada janela e aperte confirmar. Aparecem janelas novas enquanto " +
                "você fecha. Com todas fechadas, abra o antivírus da área de trabalho e siga os botões dele até o fim. " +
                "As janelas são só desenhadas na tela e o mod não sabe onde estão.",
                "lester1a"),

            new MinigameDaHistoria("hacking",
                "Hacking: são dois programas, os dois com tempo. No primeiro, ache um endereço de quatro números numa " +
                "grade que rola sem parar. No segundo, as letras rolam em colunas: pare cada coluna quando a letra " +
                "marcada em vermelho passar, até formar a senha. Os dois são só na tela e o mod não consegue ler.",
                "agency_heist3b"),

            new MinigameDaHistoria("controle dos semáforos",
                "Controle dos semáforos: o Franklin troca os sinais dos cruzamentos num mapa, pra abrir caminho pros " +
                "carros-fortes e segurar a Merryweather. Escolha o cruzamento e aperte confirmar pra trocar o sinal. " +
                "O mapa é só desenhado na tela e o mod não sabe qual cruzamento está marcado.",
                "finale_heist2a"),
        };
    }
}

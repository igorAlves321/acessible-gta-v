using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// As opções das configurações do jogo, pelo número que o menu dá a cada uma.
    /// Os números e os nomes foram anotados passando pelo menu na versão 3889 do
    /// jogo. Os números de gravação são os da documentação pública do FiveM
    /// (docs.fivem.net, profile settings).
    /// </summary>
    internal static class ConfiguracoesDoJogo
    {
        private const int MaximoNoControle = 14;
        private const int MaximoNoMouse = 200;
        private const int PassoNoMouse = 10;
        private const int MaximoDaBarra = 10;

        // Não é uma configuração: o jogo não grava nada ao trocar, só muda o desenho.
        private const string SobreMostrarComandos =
            "Isto só troca o desenho do controle na tela: a pé, de carro e outros. Não muda nada no jogo.";

        private static readonly string[] EsquemasDeControle =
        {
            "padrão", "alternativo", "canhoto", "alternativo canhoto",
            "padrão de tiro", "alternativo de tiro", "canhoto de tiro", "alternativo canhoto de tiro",
            "padrão de tiro 2", "alternativo de tiro 2", "canhoto de tiro 2", "alternativo canhoto de tiro 2",
        };

        private static readonly string[] OQueOMouseMexe = { "câmera", "veículo", "desligado" };

        private static readonly Dictionary<int, OpcaoDoMenu> PorItem = new Dictionary<int, OpcaoDoMenu>
        {
            // Controle
            [48] = new OpcaoSoLida("Mostrar comandos de", semValor: SobreMostrarComandos),
            [4] = OpcaoDoJogo.Lista("Modo de mira", 0,
                "mira assistida total", "mira assistida parcial", "mira livre assistida", "mira livre"),
            [3] = OpcaoDoJogo.Chave("Vibração", 2),
            [5] = OpcaoDoJogo.Chave("Inverter visão", 1),
            [0] = OpcaoDoJogo.Lista("Tipo de controle em terceira pessoa", 12, EsquemasDeControle),
            [1] = OpcaoDoJogo.Lista("Tipo de controle em primeira pessoa", 20, EsquemasDeControle),
            [6] = OpcaoDoJogo.Barra("Sensibilidade ao mirar em terceira pessoa", 13, MaximoNoControle),
            [127] = OpcaoDoJogo.Barra("Sensibilidade ao olhar em primeira pessoa", 232, MaximoNoControle),
            [128] = OpcaoDoJogo.Barra("Sensibilidade ao mirar em primeira pessoa", 233, MaximoNoControle),
            [140] = OpcaoDoJogo.Barra("Sensibilidade ao olhar em terceira pessoa", 14, MaximoNoControle),
            [131] = OpcaoDoJogo.Barra("Zona morta em terceira pessoa", 240, MaximoNoControle),
            [129] = OpcaoDoJogo.Barra("Zona morta em primeira pessoa", 238, MaximoNoControle),
            [132] = OpcaoDoJogo.Barra("Aceleração da visão em terceira pessoa", 241, MaximoNoControle),
            [130] = OpcaoDoJogo.Barra("Aceleração da visão em primeira pessoa", 239, MaximoNoControle),
            [47] = OpcaoDoJogo.Chave("Andar com a mira aproximada", 17),
            [170] = OpcaoDoJogo.Chave("Trocar freio de mão com abaixar", 223),
            [171] = OpcaoDoJogo.Lista("Atirar do carro", 225, "só atirar", "mirar e atirar"),

            // Teclado e mouse
            [112] = OpcaoDoJogo.Lista("Entrada do mouse", 750, "Raw Input", "DirectInput", "Windows"),
            [116] = OpcaoDoJogo.Barra("Sensibilidade do mouse", 754, MaximoNoMouse, PassoNoMouse),
            [121] = new OpcaoSoLida("Suavização do mouse"),
            [122] = OpcaoDoJogo.Chave("Mira de precisão", 762),
            [141] = OpcaoDoJogo.Chave("Inverter mouse", 15),
            [123] = OpcaoDoJogo.Chave("Mirar sem segurar o botão", 758),
            [179] = OpcaoDoJogo.Lista("Mira em primeira pessoa", 229, "normal", "mira de ferro"),
            [113] = OpcaoDoJogo.Lista("Mouse ao dirigir mexe em", 752, OQueOMouseMexe),
            [114] = OpcaoDoJogo.Lista("Mouse ao voar mexe em", 753, OQueOMouseMexe),
            [115] = OpcaoDoJogo.Lista("Mouse no submarino mexe em", 751, OQueOMouseMexe),
            [117] = OpcaoDoJogo.Barra("Sensibilidade do mouse ao dirigir", 755, MaximoNoMouse, PassoNoMouse),
            [118] = OpcaoDoJogo.Barra("Sensibilidade do mouse no avião", 756, MaximoNoMouse, PassoNoMouse),
            [119] = OpcaoDoJogo.Barra("Sensibilidade do mouse no helicóptero", 757, MaximoNoMouse, PassoNoMouse),
            [120] = OpcaoDoJogo.Barra("Sensibilidade do mouse no submarino", 760, MaximoNoMouse, PassoNoMouse),
            [142] = OpcaoDoJogo.Chave("Inverter mouse ao voar", 21),
            [143] = OpcaoDoJogo.Chave("Inverter mouse no submarino", 22),
            [144] = OpcaoDoJogo.Lista("Mouse ao voar controla", 26, "rolagem e inclinação", "direção e inclinação"),
            [145] = OpcaoDoJogo.Barra("Centralizar mouse na moto", 24, MaximoDaBarra),
            [146] = OpcaoDoJogo.Barra("Centralizar mouse no carro", 23, MaximoDaBarra),
            [147] = OpcaoDoJogo.Barra("Centralizar mouse na aeronave", 25, MaximoDaBarra),

            // Áudio
            [8] = OpcaoDoJogo.Barra("Volume dos efeitos", 300, MaximoDaBarra),
            [9] = OpcaoDoJogo.Barra("Volume da música", 306, MaximoDaBarra),
            [43] = OpcaoDoJogo.Barra("Reforço dos diálogos", 308, MaximoDaBarra),
            [13] = new OpcaoSoLida("Estação de rádio"),
            [173] = OpcaoDoJogo.Lista("Modo da rádio própria", 316, "rádio", "em sequência", "aleatório"),
            [174] = OpcaoDoJogo.Chave("Procurar músicas sozinho", 317),
            [11] = OpcaoDoJogo.Lista("Saída de som", 305, "som surround", "TV", "fone de ouvido", "caixas estéreo"),
            [175] = OpcaoDoJogo.Chave("Mudo quando o jogo sai da frente", 318),

            // Câmera
            [125] = OpcaoDoJogo.Chave("Câmeras independentes", 230),
            [17] = OpcaoDoJogo.Lista("Altura da câmera no veículo", 220, "baixa", "alta"),
            [133] = OpcaoDoJogo.Chave("Primeira pessoa, nivelar a câmera sozinha", 242),
            [126] = OpcaoDoJogo.Barra("Primeira pessoa, campo de visão", 231, MaximoDaBarra),
            [134] = OpcaoDoJogo.Chave("Primeira pessoa, câmera ao cair", 234),
            [135] = OpcaoDoJogo.Chave("Primeira pessoa, rolamento em combate", 235),
            [136] = OpcaoDoJogo.Chave("Primeira pessoa, balanço da cabeça", 236),
            [137] = OpcaoDoJogo.Chave("Primeira pessoa, cobertura em terceira pessoa", 237),
            [139] = OpcaoDoJogo.Chave("Primeira pessoa, centralizar no veículo", 244),
            [138] = OpcaoDoJogo.Chave("Primeira pessoa, câmera no capô", 243),
            [180] = OpcaoDoJogo.Chave("Primeira pessoa, câmera segue o veículo ao atirar", 245),

            // Tela
            [29] = OpcaoDoJogo.Lista("Radar do jogo", 204, "desligado", "ligado", "só marcadores"),
            [30] = OpcaoDoJogo.Chave("Informações na tela", 205),
            [31] = OpcaoDoJogo.Lista("Alvo da arma", 412, "simples", "complexo"),
            [32] = OpcaoDoJogo.Barra("Tamanho da mira simples", 415, MaximoDaBarra),
            [33] = OpcaoDoJogo.Chave("Rota do GPS", 207),
            [34] = OpcaoDoJogo.Barra("Tamanho da área segura", 212, MaximoDaBarra, invertida: true),
            [27] = OpcaoDoJogo.Chave("Efeitos de morte na tela", 226),
            [28] = OpcaoDoJogo.Chave("Legendas", 203),
            [178] = OpcaoDoJogo.Lista("Sistema de medidas", 227, "imperial", "métrico"),

            // Gráficos: as outras estão em OpcoesDeGraficos.
            [96] = OpcaoDoJogo.Chave("Ignorar limites sugeridos", 710),

            // Chat de voz
            [101] = OpcaoDoJogo.Chave("Chat de voz", 720),

            // Notificações: a documentação não diz estes números. São oito seguidos, na ordem da
            // tela, e os valores batem com ela. Ao fechar o menu o mod confere.
            [18] = OpcaoDoJogo.Chave("Avisos do celular", 800),
            [19] = OpcaoDoJogo.Chave("Avisos de estatísticas", 801),
            [20] = OpcaoDoJogo.Chave("Novidades da equipe", 802),
            [21] = OpcaoDoJogo.Chave("Novidades dos amigos", 803),
            [22] = OpcaoDoJogo.Chave("Serviços da Rockstar", 804),
            [23] = OpcaoDoJogo.Chave("Avisos da loja", 805),
            [24] = OpcaoDoJogo.Chave("Dicas", 806),
            [25] = new OpcaoSoLida("Frequência das mensagens"),

            // Rockstar Editor
            [150] = new OpcaoSoLida("Espaço reservado em disco"),
            [152] = new OpcaoSoLida("Gravar replay ao morrer"),
            [153] = new OpcaoSoLida("Privacidade no YouTube"),
            [176] = new OpcaoSoLida("Dicas do editor"),
            [177] = new OpcaoSoLida("Melhorar gráficos ao exportar vídeo"),

            // Salvamento e início
            [172] = new OpcaoSoLida("Tela inicial ao abrir o jogo"),
            [36] = new OpcaoSoLida("Salvar sozinho"),
        };

        /// <summary>A opção deste número, ou null se ela não está anotada.</summary>
        public static OpcaoDoMenu DoItem(int item) =>
            PorItem.TryGetValue(item, out OpcaoDoMenu opcao) ? opcao : OpcoesDeGraficos.DoItem(item);
    }
}

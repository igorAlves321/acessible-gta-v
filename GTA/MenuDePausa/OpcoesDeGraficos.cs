using System;
using System.Collections.Generic;
using System.Globalization;

namespace GtaAcessivel
{
    /// <summary>
    /// As opções das telas Gráficos e Gráficos avançados, pelo número que o menu dá
    /// a cada uma, e a linha delas no settings.xml. O nome de cada número foi
    /// conferido com a tela do jogo na versão 3889: o valor que estava na tela está
    /// certo, e os vizinhos seguem a mesma escala. Número fora da tabela não é falado.
    /// </summary>
    internal static class OpcoesDeGraficos
    {
        private static readonly string[] AteMuitoAlta = { "normal", "alta", "muito alta" };
        private static readonly string[] AteUltra = { "normal", "alta", "muito alta", "ultra" };

        // O jogo conta as sombras a partir do 1.
        private static readonly string[] Sombras = { null, "normal", "alta", "muito alta" };
        private static readonly string[] SombrasSuaves = { "nítidas", "suaves", "mais suaves", "as mais suaves" };
        private static readonly string[] Oclusao = { "desligada", "normal", "alta" };
        private static readonly string[] Tesselacao = { "desligada", "normal", "alta", "muito alta" };
        private static readonly string[] DirectX = { "DirectX 10", "DirectX 10.1", "DirectX 11" };

        // Destas, só o zero foi visto na tela.
        private static readonly string[] Proporcao = { "automática" };
        private static readonly string[] EscalaDaImagem = { "desligada" };

        private static readonly Dictionary<int, OpcaoDoMenu> PorItem = new Dictionary<int, OpcaoDoMenu>
        {
            [67] = Lista("Versão do DirectX", "DX_Version", DirectX),
            [56] = new OpcaoSoLida("Tipo de tela", TelaDoComputador.Tipo),
            [57] = new OpcaoSoLida("Resolução", TelaDoComputador.Resolucao),
            [61] = Lista("Proporção da tela", "AspectRatio", Proporcao),
            [60] = new OpcaoSoLida("Monitor", NumeroDoMonitor),
            [79] = Chave("FXAA", "FXAA_Enabled"),
            [80] = Vezes("MSAA", "MSAA"),
            [62] = Chave("Sincronização vertical", "VSync"),
            [66] = Chave("Pausar quando o jogo sai da frente", "PauseOnFocusLoss"),
            [77] = Barra("Densidade da população", "CityDensity"),
            [78] = Barra("Variedade da população", "PedVarietyMultiplier"),
            [89] = Barra("Escala de distância", "LodScale"),
            [68] = Lista("Qualidade das texturas", "TextureQuality", AteMuitoAlta),
            [69] = Lista("Qualidade dos shaders", "ShaderQuality", AteMuitoAlta),
            [70] = Lista("Qualidade das sombras", "ShadowQuality", Sombras),
            [71] = Lista("Qualidade dos reflexos", "ReflectionQuality", AteUltra),
            [72] = Vezes("MSAA dos reflexos", "ReflectionMSAA"),
            [73] = Lista("Qualidade da água", "WaterQuality", AteMuitoAlta),
            [74] = Lista("Qualidade das partículas", "ParticleQuality", AteMuitoAlta),
            [75] = Lista("Qualidade da grama", "GrassQuality", AteUltra),
            [76] = Lista("Sombras suaves", "Shadow_SoftShadows", SombrasSuaves),
            [86] = Lista("Efeitos de pós-processamento", "PostFX", AteUltra),
            [88] = Barra("Desfoque de movimento", "MotionBlurStrength"),
            [87] = Chave("Profundidade de campo", "DoF"),
            [83] = Vezes("Filtro anisotrópico", "AnisotropicFiltering"),
            [84] = Lista("Oclusão de ambiente", "SSAO", Oclusao),
            [85] = Lista("Tesselação", "Tessellation", Tesselacao),

            // Gráficos avançados
            [90] = Chave("Sombras longas", "Shadow_LongShadows"),
            [91] = Chave("Sombras em alta resolução", "UltraShadows_Enabled"),
            [92] = Chave("Mais detalhes ao voar", "HdStreamingInFlight"),
            [93] = Barra("Escala de distância estendida", "MaxLodScale"),
            [81] = Lista("Escala da imagem", "SamplingMode", EscalaDaImagem),
        };

        /// <summary>A opção deste número, ou null se ela não é de gráficos.</summary>
        public static OpcaoDoMenu DoItem(int item) => PorItem.TryGetValue(item, out OpcaoDoMenu opcao) ? opcao : null;

        private static OpcaoDoMenu Lista(string nome, string chave, string[] valores) =>
            new OpcaoSoLida(nome, () =>
            {
                int? posicao = Inteiro(chave);
                string valor = posicao >= 0 && posicao < valores.Length ? valores[posicao.Value] : null;
                return valor == null ? null : Texto.De(valor);
            });

        private static OpcaoDoMenu Chave(string nome, string chave) => new OpcaoSoLida(nome, () =>
        {
            switch (ArquivoDeGraficos.Valor(chave))
            {
                case "true":
                case "1":
                    return Texto.De("ligado");
                case "false":
                case "0":
                    return Texto.De("desligado");
                default:
                    return null;
            }
        });

        /// <summary>Amostras: 0 é desligado, 8 é "8 vezes".</summary>
        private static OpcaoDoMenu Vezes(string nome, string chave) => new OpcaoSoLida(nome, () =>
        {
            int? vezes = Inteiro(chave);
            if (vezes == null || vezes < 0)
                return null;

            return vezes == 0 ? Texto.De("desligado") : Texto.De("{0} vezes", vezes);
        });

        private static OpcaoDoMenu Barra(string nome, string chave) => new OpcaoSoLida(nome, () =>
        {
            bool leu = float.TryParse(ArquivoDeGraficos.Valor(chave), NumberStyles.Float,
                CultureInfo.InvariantCulture, out float parte);
            return leu && parte >= 0f && parte <= 1f ? (int)Math.Round(parte * 100f) + "%" : null;
        }, ehBarra: true);

        // O arquivo conta os monitores do zero e a tela conta do um.
        private static string NumeroDoMonitor() => (Inteiro("OutputIndex") + 1)?.ToString();

        private static int? Inteiro(string chave) =>
            int.TryParse(ArquivoDeGraficos.Valor(chave), out int valor) ? valor : (int?)null;
    }
}

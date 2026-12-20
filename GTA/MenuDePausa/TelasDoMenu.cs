using System;
using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// As listas do menu de pausa, pelos números que o jogo dá a elas. Anotadas
    /// passando pelo menu na versão 3889 do jogo.
    /// </summary>
    internal static class TelasDoMenu
    {
        public const int Nenhuma = -1;
        public const int Estatisticas = 50;
        public const int ListaDeOpcoes = 51;
        public const int CategoriasDeTeclas = 149;
        public const int LinhasDeTeclas = 150;

        /// <summary>Passa por um instante ao entrar em "Configurar teclas", antes da lista.</summary>
        public const int EntrandoNasTeclas = 148;

        public const int Missao = 15;
        public const int Ajuda = 19;
        public const int Dialogos = 20;
        public const int NotificacoesDoResumo = 21;

        public const int RepetirMissao = 75;
        public const int RepetirEstranhos = 133;
        public const int CarregarJogo = 26;
        public const int NovoJogo = 25;
        public const int EnviarJogoSalvo = 153;
        public const int SairDoJogo = 143;

        public const int AbaMapa = 0;
        public const int AbaResumo = 1;
        public const int AbaJogo = 5;
        public const int AbaConfiguracoes = 6;
        public const int AbaEstatisticas = 10;

        private const int Controle = 24;
        private const int TecladoEMouse = 140;
        private const int Teclas = 131;
        private const int Audio = 22;
        private const int Camera = 136;
        private const int Tela = 23;
        public const int Graficos = 137;
        public const int GraficosAvancados = 138;
        private const int ChatDeVoz = 139;
        private const int Notificacoes = 93;
        private const int Editor = 146;
        private const int Salvamento = 32;
        private const int Creditos = 159;

        private const string RestaurarPadroes = "Restaurar padrões";

        private static readonly Dictionary<int, string> Categorias = new Dictionary<int, string>
        {
            [Controle] = "Controle",
            [TecladoEMouse] = "Teclado e mouse",
            [Teclas] = "Configurar teclas",
            [Audio] = "Áudio",
            [Camera] = "Câmera",
            [Tela] = "Tela",
            [Graficos] = "Gráficos",
            [GraficosAvancados] = "Gráficos avançados",
            [ChatDeVoz] = "Chat de voz",
            [Notificacoes] = "Notificações",
            [Editor] = "Rockstar Editor",
            [Salvamento] = "Salvamento e início",

            [Missao] = "Missão",
            [Ajuda] = "Ajuda",
            [Dialogos] = "Diálogos",
            [NotificacoesDoResumo] = "Notificações",

            [RepetirMissao] = "Repetir missão",
            [RepetirEstranhos] = "Repetir estranhos e doidos",
            [CarregarJogo] = "Carregar jogo",
            [NovoJogo] = "Novo jogo",
            [EnviarJogoSalvo] = "Enviar jogo salvo",
            [Creditos] = "Créditos e avisos legais",
            [SairDoJogo] = "Sair do jogo",
        };

        // Na ordem da tela. Ao entrar numa lista, o jogo só diz a posição.
        private static readonly Dictionary<int, int[]> CategoriasDaAba = new Dictionary<int, int[]>
        {
            [AbaResumo] = new[] { Missao, Ajuda, Dialogos, NotificacoesDoResumo },
            [AbaJogo] = new[]
            {
                RepetirMissao, RepetirEstranhos, CarregarJogo, NovoJogo, EnviarJogoSalvo, Creditos, SairDoJogo,
            },
            [AbaConfiguracoes] = new[]
            {
                Controle, TecladoEMouse, Teclas, Audio, Camera, Tela, Graficos,
                GraficosAvancados, ChatDeVoz, Notificacoes, Editor, Salvamento,
            },
        };

        // Ao entrar numa categoria, o jogo não diz qual opção está focada: é a primeira da tela.
        private static readonly Dictionary<int, int> PrimeiraOpcao = new Dictionary<int, int>
        {
            [Controle] = 48,
            [TecladoEMouse] = 112,
            [Audio] = 8,
            [Camera] = 125,
            [Tela] = 29,
            [Graficos] = 96,
            [GraficosAvancados] = 90,
            [ChatDeVoz] = 101,
            [Notificacoes] = 18,
            [Editor] = 150,
            [Salvamento] = 172,
        };

        // Linhas que são um comando, pela posição delas na categoria.
        private static readonly Dictionary<Tuple<int, int>, string> Comandos = new Dictionary<Tuple<int, int>, string>
        {
            [Tuple.Create(Controle, 17)] = "Calibrar controle",
            [Tuple.Create(Controle, 18)] = RestaurarPadroes,
            [Tuple.Create(TecladoEMouse, 20)] = RestaurarPadroes,
            [Tuple.Create(Audio, 6)] = "Busca rápida de músicas",
            [Tuple.Create(Audio, 7)] = "Busca completa de músicas",
            [Tuple.Create(Audio, 10)] = RestaurarPadroes,
            [Tuple.Create(Camera, 11)] = RestaurarPadroes,
            [Tuple.Create(Tela, 15)] = "Brilho",
            [Tuple.Create(Tela, 10)] = RestaurarPadroes,
            [Tuple.Create(Graficos, 34)] = RestaurarPadroes,
            [Tuple.Create(GraficosAvancados, 7)] = RestaurarPadroes,
            [Tuple.Create(ChatDeVoz, 14)] = RestaurarPadroes,
        };

        public static bool EhCategoria(int tela) => Categorias.ContainsKey(tela);

        public static bool AbreLista(int tela) =>
            EhCategoria(tela) || tela == CategoriasDeTeclas || AbasDoMenuDePausa.EhAba(tela);

        public static string NomeDaCategoria(int tela) => Categorias.TryGetValue(tela, out string nome) ? Texto.De(nome) : null;

        /// <summary>A categoria nesta posição da lista da aba, ou Nenhuma.</summary>
        public static int CategoriaNaPosicao(int aba, int posicao)
        {
            if (!CategoriasDaAba.TryGetValue(aba, out int[] categorias))
                return Nenhuma;

            return posicao >= 0 && posicao < categorias.Length ? categorias[posicao] : Nenhuma;
        }

        /// <summary>Onde a categoria está na lista da aba dela, contando do zero. False se ela não está numa lista conhecida.</summary>
        public static bool PosicaoDaCategoria(int categoria, out int indice, out int total)
        {
            foreach (int[] categorias in CategoriasDaAba.Values)
            {
                indice = Array.IndexOf(categorias, categoria);
                total = categorias.Length;
                if (indice >= 0)
                    return true;
            }

            indice = total = 0;
            return false;
        }

        /// <summary>O número da primeira opção da categoria, ou null se ela não tem opções.</summary>
        public static int? PrimeiraOpcaoDe(int categoria) =>
            PrimeiraOpcao.TryGetValue(categoria, out int item) ? item : (int?)null;

        public static string ComandoDe(int categoria, int posicao) =>
            Comandos.TryGetValue(Tuple.Create(categoria, posicao), out string nome) ? nome : null;

        public static bool RestauraPadroes(string comando) => comando == RestaurarPadroes;
    }
}

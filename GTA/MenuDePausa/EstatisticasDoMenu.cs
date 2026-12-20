using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// A aba Estatísticas: o resumo de cada categoria, pra um dos três personagens.
    /// Cada número sai com o nome dele, e não com o da linha da tela, e o resumo
    /// começa com o nome do personagem: assim ele está certo mesmo se a tela mostrar outro.
    /// </summary>
    internal sealed class EstatisticasDoMenu
    {
        private const int ArmasNoResumo = 3;
        private const int SemCategoria = -1;
        private const int PosicaoDasArmas = 6;
        private const int PosicaoDosCemPorCento = 7;

        // Na ordem dos prefixos do jogo: SP0, SP1 e SP2.
        private static readonly string[] Personagens = { "Michael", "Franklin", "Trevor" };

        private sealed class Categoria
        {
            public string Nome;
            public Estatistica[] Numeros;
        }

        // Na ordem da tela.
        private static readonly Categoria[] Categorias =
        {
            Nova("Habilidades",
                Estatistica.Habilidade("Especial", "SPECIAL_ABILITY_UNLOCKED"),
                Estatistica.Habilidade("Vigor", "STAMINA"),
                Estatistica.Habilidade("Tiro", "SHOOTING_ABILITY"),
                Estatistica.Habilidade("Força", "STRENGTH"),
                Estatistica.Habilidade("Furtividade", "STEALTH_ABILITY"),
                Estatistica.Habilidade("Voo", "FLYING_ABILITY"),
                Estatistica.Habilidade("Direção", "WHEELIE_ABILITY"),
                Estatistica.Habilidade("Fôlego", "LUNG_CAPACITY")),
            Nova("Geral",
                Estatistica.Tempo("Tempo jogado", "TOTAL_PLAYING_TIME"),
                Estatistica.Quantidade("Missões concluídas", "MISSIONS_PASSED"),
                Estatistica.Quantidade("Mortes", "DEATHS"),
                Estatistica.Quantidade("Mortes por explosão", "DIED_IN_EXPLOSION"),
                Estatistica.Quantidade("Mortes por queda", "DIED_IN_FALL"),
                Estatistica.Distancia("Distância andando", "DIST_WALKING"),
                Estatistica.Distancia("Distância correndo", "DIST_RUNNING")),
            Nova("Crimes",
                Estatistica.Quantidade("Prisões", "BUSTED"),
                Estatistica.Quantidade("Vezes procurado", "NO_TIMES_WANTED_LEVEL"),
                Estatistica.Quantidade("Estrelas ganhas", "STARS_ATTAINED"),
                Estatistica.Quantidade("Estrelas despistadas", "STARS_EVADED"),
                Estatistica.Quantidade("Policiais mortos", "KILLS_COP"),
                Estatistica.Quantidade("Inocentes mortos", "KILLS_INNOCENTS")),
            Nova("Veículos",
                Estatistica.Distancia("Distância de carro", "DIST_DRIVING_CAR"),
                Estatistica.Tempo("Tempo de carro", "TIME_DRIVING_CAR"),
                Estatistica.Quantidade("Batidas de carro", "NUMBER_CRASHES_CARS"),
                Estatistica.Quantidade("Carros roubados", "NUMBER_STOLEN_CARS"),
                Estatistica.Quantidade("Motos roubadas", "NUMBER_STOLEN_BIKES"),
                Estatistica.Quantidade("Carros explodidos", "CARS_EXPLODED")),
            Nova("Dinheiro",
                Estatistica.Dolares("Dinheiro", "TOTAL_CASH"),
                Estatistica.Dolares("Gasto no total", "MONEY_TOTAL_SPENT"),
                Estatistica.Dolares("Gasto em oficinas", "MONEY_SPENT_CAR_MODS"),
                Estatistica.Dolares("Gasto em armas", "MONEY_SPENT_IN_BUYING_GUNS"),
                Estatistica.Dolares("Gasto em roupas", "MONEY_SPENT_IN_CLOTHES")),
            Nova("Combate",
                Estatistica.Quantidade("Tiros dados", "SHOTS"),
                Estatistica.Quantidade("Tiros que acertaram", "HITS"),
                Estatistica.Quantidade("Pessoas mortas", "KILLS"),
                Estatistica.Quantidade("Mortes com tiro na cabeça", "HEADSHOTS"),
                Estatistica.Quantidade("Mortes em silêncio", "KILLS_STEALTH")),
            Nova("Armas"),
            Nova("Lista dos 100%",
                Estatistica.PorcentagemGeral("Jogo completo", "TOTAL_PROGRESS_MADE")),
        };

        private static readonly Estatistica[] MortesPorArma =
        {
            Estatistica.Quantidade("Socos", "UNARMED_KILLS"),
            Estatistica.Quantidade("Faca", "KNIFE_KILLS"),
            Estatistica.Quantidade("Cassetete", "NIGHTSTICK_KILLS"),
            Estatistica.Quantidade("Pé de cabra", "CROWBAR_KILLS"),
            Estatistica.Quantidade("Martelo", "HAMMER_KILLS"),
            Estatistica.Quantidade("Taco de beisebol", "BAT_KILLS"),
            Estatistica.Quantidade("Taco de golfe", "GCLUB_KILLS"),
            Estatistica.Quantidade("Pistola", "PISTOL_KILLS"),
            Estatistica.Quantidade("Pistola de combate", "CMBTPISTOL_KILLS"),
            Estatistica.Quantidade("Pistola .50", "PISTOL50_KILLS"),
            Estatistica.Quantidade("Pistola AP", "APPISTOL_KILLS"),
            Estatistica.Quantidade("Microsubmetralhadora", "MICROSMG_KILLS"),
            Estatistica.Quantidade("Submetralhadora", "SMG_KILLS"),
            Estatistica.Quantidade("Submetralhadora de assalto", "ASLTSMG_KILLS"),
            Estatistica.Quantidade("Fuzil de assalto", "ASLTRIFLE_KILLS"),
            Estatistica.Quantidade("Carabina", "CRBNRIFLE_KILLS"),
            Estatistica.Quantidade("Fuzil avançado", "ADVRIFLE_KILLS"),
            Estatistica.Quantidade("Metralhadora", "MG_KILLS"),
            Estatistica.Quantidade("Metralhadora de combate", "CMBTMG_KILLS"),
            Estatistica.Quantidade("Escopeta", "PUMP_KILLS"),
            Estatistica.Quantidade("Escopeta de cano serrado", "SAWNOFF_KILLS"),
            Estatistica.Quantidade("Escopeta bullpup", "BULLPUP_KILLS"),
            Estatistica.Quantidade("Escopeta de assalto", "ASLTSHTGN_KILLS"),
            Estatistica.Quantidade("Rifle de precisão", "SNIPERRFL_KILLS"),
        };

        private int _personagem;
        private int _posicao = SemCategoria;

        public bool TemCategoria => _posicao != SemCategoria;

        /// <summary>O menu abre no personagem com que se joga.</summary>
        public void Reiniciar()
        {
            _posicao = SemCategoria;
            _personagem = DoJogador();
        }

        public void Sair() => _posicao = SemCategoria;

        /// <summary>O nome e o resumo da categoria nesta posição da tela, ou null se ela não existe.</summary>
        /// <param name="dizerPosicao">Junta ao nome a posição na lista ("Crimes, 3 de 8").</param>
        public string Focar(int posicao, bool dizerPosicao)
        {
            bool existe = posicao >= 0 && posicao < Categorias.Length;
            _posicao = existe ? posicao : SemCategoria;
            if (!existe)
                return null;

            string nome = Texto.De(Categorias[posicao].Nome);
            return (dizerPosicao ? PosicaoNaLista.Junto(nome, posicao, Categorias.Length) : nome) + ". " + Resumo();
        }

        /// <summary>Esquerda e direita trocam de personagem, como na tela.</summary>
        public string TrocarPersonagem(int direcao)
        {
            if (_posicao == PosicaoDosCemPorCento)
                return null;

            _personagem = Numeros.AndarEmCirculo(_personagem, direcao, Personagens.Length);
            return Resumo();
        }

        private string Resumo()
        {
            bool armas = _posicao == PosicaoDasArmas;
            string numeros = Juntar(armas ? ArmasMaisUsadas() : Categorias[_posicao].Numeros);
            if (numeros.Length == 0)
                numeros = Texto.De(armas ? "nenhuma morte contada" : "não consegui ler os números");

            if (_posicao == PosicaoDosCemPorCento)
                return numeros + ".";

            string titulo = armas
                ? Texto.De("{0}, mortes com cada arma", Personagens[_personagem])
                : Personagens[_personagem];
            return titulo + ". " + numeros + ".";
        }

        private string Juntar(IEnumerable<Estatistica> numeros) =>
            string.Join(", ", numeros.Select(numero => numero.Descrever(_personagem)).Where(texto => texto != null));

        private IEnumerable<Estatistica> ArmasMaisUsadas() => MortesPorArma
            .Where(arma => arma.Numero(_personagem) > 0)
            .OrderByDescending(arma => arma.Numero(_personagem))
            .Take(ArmasNoResumo);

        private static int DoJogador()
        {
            switch ((PedHash)Game.Player.Character.Model.Hash)
            {
                case PedHash.Franklin: return 1;
                case PedHash.Trevor: return 2;
                default: return 0;
            }
        }

        private static Categoria Nova(string nome, params Estatistica[] numeros) =>
            new Categoria { Nome = nome, Numeros = numeros };
    }
}

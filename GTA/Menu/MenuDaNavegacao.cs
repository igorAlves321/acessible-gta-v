using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Pra onde você vai e por onde: destino (o marcador seguido ou o waypoint),
    /// distância pela rua, tempo até lá, próxima curva do GPS, rua, rumo e altitude.
    /// </summary>
    public static class MenuDaNavegacao
    {
        // Abaixo disso o jogador está parado ou quase: o tempo até o destino seria um número sem sentido.
        private const float VelocidadeMinimaDaEstimativa = 1f; // m/s

        // O jogo devolve 100000 quando não acha rota (ruas daquela parte do mapa não carregadas).
        private const float DistanciaQueIndicaFalhaDaRota = 99999f;

        // Daí pra cima, a próxima curva é dita em quilômetros. O número redondo
        // anda de 10 em 10, então a partir de 995 m ele já daria "1000 metros".
        private const float InicioDosQuilometrosM = 995f;
        private const float MetrosNumQuilometro = 1000f;

        /// <param name="destino">O destino que o bipe segue, ou null sem destino.</param>
        public static MenuFalado Criar(Func<Vector3?> destino) => new MenuFalado("Navegação",
            ComDestino("Destino", destino, ModPrincipal.DescreverRumo),
            ComDestino("Distância pela rua", destino, DistanciaPelaRua),
            ComDestino("Tempo até o destino", destino, TempoAteODestino),
            ComDestino("Próxima curva", destino, ProximaCurva),
            new ItemDeMenu("Rua", Rua),
            new ItemDeMenu("Rumo", () => RumoDe(Corpo.De(Game.Player.Character))),
            new ItemDeMenu("Altitude", Altitude));

        /// <summary>Item que só faz sentido com destino. Sem ele, diz isso.</summary>
        internal static ItemDeMenu ComDestino(string nome, Func<Vector3?> destino, Func<Vector3, string> ler)
        {
            return new ItemDeMenu(nome, () =>
            {
                Vector3? alvo = destino();
                return alvo.HasValue ? ler(alvo.Value) : Texto.De("nenhum destino marcado");
            });
        }

        /// <summary>"45 graus, nordeste", pra onde a pessoa ou o veículo aponta.</summary>
        internal static string RumoDe(Entity quem) => Bussola.RumoEmGraus(Bussola.GrausDoHeading(quem.Heading));

        /// <summary>"120 metros acima do mar" ou, mergulhando, "8 metros abaixo do nível do mar".</summary>
        internal static string AcimaDoMar(float altura)
        {
            return altura >= 0f
                ? Texto.De("{0} acima do mar", TextoDeDistancia.Metros(altura))
                : Texto.De("{0} abaixo do nível do mar", TextoDeDistancia.Metros(-altura));
        }

        /// <summary>
        /// Tempo até o destino na velocidade de agora. Em linha reta quando é o
        /// que vale (aeronave, barco) ou quando o jogo não achou a rota.
        /// </summary>
        internal static string TempoAteODestino(Vector3 destino)
        {
            Entity eu = Corpo.De(Game.Player.Character);
            if (eu.Speed < VelocidadeMinimaDaEstimativa)
                return Texto.De("parado, sem como calcular");

            Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
            float metros = 0f;
            bool pelaRua = (veiculo == null || Veiculos.EhDeRua(veiculo)) && TentarDistanciaPelaRua(destino, out metros);
            if (!pelaRua)
                metros = Geometria.Distancia2D(eu.Position, destino);

            string tempo = TextoDeTempo.Aproximado(metros / eu.Speed);
            return pelaRua ? tempo : Texto.De("{0}, em linha reta", tempo);
        }

        private static string DistanciaPelaRua(Vector3 destino)
        {
            return TentarDistanciaPelaRua(destino, out float metros)
                ? TextoDeDistancia.MetrosOuQuilometros(metros)
                : Texto.De("o jogo não achou a rota agora");
        }

        /// <summary>Distância pelas ruas do GPS do jogo. False se ele não achou rota.</summary>
        private static bool TentarDistanciaPelaRua(Vector3 destino, out float metros)
        {
            Vector3 aqui = Corpo.De(Game.Player.Character).Position;
            Vector3 ate = Terreno.ComAlturaSeFaltar(destino);
            metros = Function.Call<float>(Hash.CALCULATE_TRAVEL_DISTANCE_BETWEEN_POINTS,
                aqui.X, aqui.Y, aqui.Z, ate.X, ate.Y, ate.Z);
            return metros >= 0f && metros < DistanciaQueIndicaFalhaDaRota;
        }

        /// <summary>A mesma curva que a navegação curva a curva fala, mas na hora que você pede.</summary>
        private static string ProximaCurva(Vector3 destino)
        {
            ModPrincipal.LerProximaDirecao(destino, out int codigo, out float metros, out _);

            // Contra a rota, a distância pode vir sem sentido. O mesmo código aparece com a rota sendo calculada.
            if (codigo == ModPrincipal.CodigoContraARota)
                return Texto.De("dê meia-volta, ou o jogo ainda está calculando a rota");
            if (!ModPrincipal.DistanciaDaCurvaValida(metros))
                return Texto.De("o jogo não achou a rota agora");

            // Número redondo, como nos avisos ("350 metros", não "347"); na
            // estrada a curva pode estar a quilômetros.
            string ate = metros < InicioDosQuilometrosM
                ? TextoDeDistancia.MetrosRedondos(metros)
                : TextoDeDistancia.MetrosOuQuilometros(Math.Max(metros, MetrosNumQuilometro));
            bool fechada = ModPrincipal.CurvaFechada(codigo);
            if (ModPrincipal.CurvaAEsquerda(codigo))
                return fechada ? Texto.De("curva fechada à esquerda em {0}", ate) : Texto.De("à esquerda em {0}", ate);
            if (ModPrincipal.CurvaADireita(codigo))
                return fechada ? Texto.De("curva fechada à direita em {0}", ate) : Texto.De("à direita em {0}", ate);
            if (codigo == ModPrincipal.CodigoSigaReto)
                return Texto.De("siga reto no cruzamento em {0}", ate);

            // Os outros códigos são seguir a rota ou o GPS sem saber a rota agora.
            return Texto.De("nenhuma curva pra avisar");
        }

        private static string Rua()
        {
            string rua = ModPrincipal.NomeDaRua(Game.Player.Character.Position, out _);
            return string.IsNullOrEmpty(rua) ? Texto.De("Rua desconhecida") : rua;
        }

        private static string Altitude()
        {
            Ped eu = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            return AcimaDoMar(veiculo != null ? veiculo.Position.Z : Corpo.AlturaDosPes(eu));
        }
    }
}

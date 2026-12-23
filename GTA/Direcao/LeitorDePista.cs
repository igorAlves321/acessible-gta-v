using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O que o jogo diz de um nó de rua. Só os valores que o mod usa.</summary>
    [Flags]
    public enum PropriedadesDoNo
    {
        Nenhuma = 0,

        /// <summary>Estrada de terra ou trilha.</summary>
        ForaDeEstrada = 1,
        Rodovia = 64,
        Cruzamento = 128,
    }

    /// <summary>Pergunta ao jogo sobre as ruas em volta. Leitura estranha é tratada como falta de leitura.</summary>
    public static class LeitorDePista
    {
        /// <summary>Metros em volta do carro que precisam estar carregados. Nada além disso pode ser conferido.</summary>
        private const float RaioConhecido = 75f;

        /// <summary>Trecho menor que isso, em metros, não tem rumo confiável.</summary>
        private const float ComprimentoMinimo = 1f;

        // Busca do rumo de um nó. Inclui ruas de pouco movimento. O ponto da busca é
        // o próprio nó, com a altura dele, então altura e distância pesam igual.
        private const int IncluirNosDesligados = 1;
        private const int SoNosComTransito = 0;
        private const float PesoDaAltura = 1f;

        /// <summary>Acima disso (cosseno de uns 45 graus) o rumo do nó tem lado certo.</summary>
        private const float AlinhamentoDoNo = 0.7f;

        /// <summary>A leitura da beira vai pro log no máximo uma vez nesse tempo, pra não encher o arquivo.</summary>
        private const int IntervaloDoRegistroDaBeiraMs = 15000;

        private static readonly Intervalo RegistroDaBeira = new Intervalo(IntervaloDoRegistroDaBeiraMs);

        /// <summary>
        /// O jogo já carregou as ruas em volta? Se não, nenhum aviso de pista vale,
        /// nem o de que o carro saiu dela.
        /// </summary>
        public static bool TemDados(Vector3 ponto)
        {
            return Function.Call<bool>(Hash.ARE_NODES_LOADED_FOR_AREA,
                ponto.X - RaioConhecido, ponto.Y - RaioConhecido,
                ponto.X + RaioConhecido, ponto.Y + RaioConhecido);
        }

        /// <summary>O asfalto (ou a terra da estrada) está debaixo deste ponto?</summary>
        public static bool PontoNaRua(Vector3 ponto, Vehicle veiculo)
        {
            return Function.Call<bool>(Hash.IS_POINT_ON_ROAD, ponto.X, ponto.Y, ponto.Z, veiculo);
        }

        /// <summary>O trecho de rua mais perto, virado pro rumo pedido. Null se o jogo não achou.</summary>
        public static TrechoDePista TrechoMaisPerto(Vector3 ponto, Vector3 rumo, bool soRuasPrincipais)
        {
            var inicio = new OutputArgument();
            var fim = new OutputArgument();
            var faixasDeIda = new OutputArgument();
            var faixasDeVolta = new OutputArgument();
            var canteiro = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_CLOSEST_ROAD, ponto.X, ponto.Y, ponto.Z,
                ComprimentoMinimo, 1 /* qualquer número de faixas */,
                inicio, fim, faixasDeIda, faixasDeVolta, canteiro, soRuasPrincipais);
            if (!achou)
                return null;

            var trecho = new TrechoDePista(inicio.GetResult<Vector3>(), fim.GetResult<Vector3>(),
                faixasDeIda.GetResult<int>(), faixasDeVolta.GetResult<int>(), canteiro.GetResult<float>());
            if (!ServePraGuiar(trecho, ponto))
                return null;

            return Vector3.Dot(trecho.Rumo, Geometria.SemAltura(rumo)) >= 0f ? trecho : trecho.Invertido();
        }

        /// <summary>
        /// Os trechos de rua com trânsito em volta, do mais perto pro mais longe. Beco e
        /// entrada de garagem ficam de fora.
        /// </summary>
        public static IEnumerable<TrechoDePista> TrechosComTransito(Vector3 ponto, Vector3 rumo, int quantosNos)
        {
            for (int qual = 1; qual <= quantosNos; qual++)
            {
                var posicao = new OutputArgument();
                bool achou = Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING,
                    ponto.X, ponto.Y, ponto.Z, qual, posicao, new OutputArgument(), new OutputArgument(),
                    SoNosComTransito, PesoDaAltura, 0f);
                if (!achou)
                    yield break;

                Vector3 no = posicao.GetResult<Vector3>();
                if (Geometria.Distancia2D(no, ponto) > RaioConhecido)
                    yield break;

                TrechoDePista trecho = TrechoMaisPerto(no, rumo, false);
                if (trecho != null)
                    yield return trecho;
            }
        }

        /// <summary>Completa o trecho com o que exige mais perguntas: cruzamentos, sentido e largura.</summary>
        public static void Detalhar(TrechoDePista trecho)
        {
            trecho.NoInicio = LerNo(trecho.Inicio);
            trecho.NoFim = LerNo(trecho.Fim);
            trecho.Sentido = LerSentido(trecho);

            if (TentarBeiraDireita(trecho, out float beira))
                trecho.EstreitarAte(beira);
        }

        /// <summary>
        /// A pista que sai dessas medidas existe perto do ponto? Em vez de julgar
        /// cada número, monta a pista e confere o resultado: ela tem que ter rumo,
        /// ter faixa pra andar, e caber e passar na área que o jogo carregou. Uma
        /// leitura com lixo dá uma pista enorme ou longe daqui.
        /// </summary>
        private static bool ServePraGuiar(TrechoDePista trecho, Vector3 ponto)
        {
            bool temFaixa = Math.Min(trecho.FaixasNoSentido, trecho.FaixasContrarias) >= 0
                && Math.Max(trecho.FaixasNoSentido, trecho.FaixasContrarias) > 0;
            return temFaixa && trecho.Comprimento >= ComprimentoMinimo
                && trecho.AteABeiraMaisLonge <= RaioConhecido
                && trecho.DistanciaAteAPista(ponto) <= RaioConhecido;
        }

        private static PropriedadesDoNo LerNo(Vector3 no)
        {
            var densidade = new OutputArgument();
            var propriedades = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_VEHICLE_NODE_PROPERTIES, no.X, no.Y, no.Z, densidade, propriedades);
            return achou ? (PropriedadesDoNo)propriedades.GetResult<int>() : PropriedadesDoNo.Nenhuma;
        }

        /// <summary>
        /// Em mão única, a contagem de faixas e o rumo do nó têm que concordar.
        /// Uma leitura só, errada, mandaria o jogador pra contramão.
        /// </summary>
        private static SentidoDaVia LerSentido(TrechoDePista trecho)
        {
            if (trecho.MaoDupla)
                return SentidoDaVia.AFavor;

            float alinhamento = AlinhamentoComONo(trecho);
            if (trecho.FaixasNoSentido == 0)
                return alinhamento < -AlinhamentoDoNo ? SentidoDaVia.Contra : SentidoDaVia.Desconhecido;
            return alinhamento > -AlinhamentoDoNo ? SentidoDaVia.AFavor : SentidoDaVia.Desconhecido;
        }

        /// <summary>1 = o nó aponta pro rumo do trecho, -1 = pro lado contrário, 0 = não deu pra saber.</summary>
        private static float AlinhamentoComONo(TrechoDePista trecho)
        {
            // Nó de cruzamento aponta pra qualquer uma das ruas: prefere a outra ponta.
            bool fimEhCruzamento = trecho.NoFim.HasFlag(PropriedadesDoNo.Cruzamento);
            Vector3 no = fimEhCruzamento ? trecho.Inicio : trecho.Fim;

            var posicao = new OutputArgument();
            var heading = new OutputArgument();
            var faixas = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING,
                no.X, no.Y, no.Z, 1, posicao, heading, faixas, IncluirNosDesligados, PesoDaAltura, 0f);
            if (!achou)
                return 0f;

            return Vector3.Dot(Geometria.DirecaoDoHeading(heading.GetResult<float>()), trecho.Rumo);
        }

        private static bool TentarBeiraDireita(TrechoDePista trecho, out float beira)
        {
            Vector3 meio = trecho.Meio;
            float heading = Geometria.HeadingDe(trecho.Direita);
            var ponto = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_ROAD_BOUNDARY_USING_HEADING,
                meio.X, meio.Y, meio.Z, heading, ponto);

            Vector3 lido = achou ? ponto.GetResult<Vector3>() : Vector3.Zero;
            beira = achou ? trecho.Lateral(lido) : 0f;
            if (RegistroDaBeira.Passou(Relogio.Agora))
                RegistrarBeira(trecho, heading, achou, lido, beira);
            return achou && beira > 0f;
        }

        /// <summary>
        /// Não está confirmado se o heading desse native é o da rua ou o do lado
        /// procurado. Com o certo, o ponto cai à direita e quase sem avanço; com o
        /// errado, cai à esquerda, adiante ou atrás. O log mostra qual dos dois acontece.
        /// </summary>
        private static void RegistrarBeira(TrechoDePista trecho, float heading, bool achou, Vector3 lido, float lateral)
        {
            if (!achou)
            {
                Log.Info("Beira da rua: o jogo não achou. Heading pedido " + heading.ToString("F0") + ".");
                return;
            }

            float adiante = trecho.Avanco(lido) - trecho.Comprimento / 2f;
            Log.Info("Beira da rua: " + lateral.ToString("F1") + " m pro lado (positivo = à direita), "
                + adiante.ToString("F1") + " m adiante do meio do trecho. Heading pedido " + heading.ToString("F0")
                + ", rumo do trecho " + Geometria.HeadingDe(trecho.Rumo).ToString("F0") + ", " + trecho + ".");
        }
    }
}

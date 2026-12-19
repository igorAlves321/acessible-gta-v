using System;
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
        private const float RaioDosNosCarregados = 60f;
        private const int MaximoDeFaixas = 12;
        private const float CanteiroMaximo = 60f;
        private const float ComprimentoMaximo = 600f;
        private const float BeiraMaxima = 40f;

        // Parâmetros da busca de nós: inclui ruas de pouco movimento e pesa mais
        // a diferença de altura, pra não pegar o viaduto de cima.
        private const int IncluirNosDesligados = 1;
        private const float PesoDaAltura = 3f;

        /// <summary>Acima disso (cosseno de uns 45 graus) o rumo do nó tem lado certo.</summary>
        private const float AlinhamentoDoNo = 0.7f;

        /// <summary>
        /// O jogo carrega os nós aos poucos. Sem eles, as outras perguntas
        /// respondem "não achei", o que é diferente de "não tem rua".
        /// </summary>
        public static bool TemDados(Vector3 ponto)
        {
            return Function.Call<bool>(Hash.ARE_NODES_LOADED_FOR_AREA,
                ponto.X - RaioDosNosCarregados, ponto.Y - RaioDosNosCarregados,
                ponto.X + RaioDosNosCarregados, ponto.Y + RaioDosNosCarregados);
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
            bool achou = Function.Call<bool>(Hash.GET_CLOSEST_ROAD, ponto.X, ponto.Y, ponto.Z, 1f, 1,
                inicio, fim, faixasDeIda, faixasDeVolta, canteiro, soRuasPrincipais);
            if (!achou)
                return null;

            var trecho = new TrechoDePista(inicio.GetResult<Vector3>(), fim.GetResult<Vector3>(),
                faixasDeIda.GetResult<int>(), faixasDeVolta.GetResult<int>(), canteiro.GetResult<float>());
            if (!Plausivel(trecho))
                return null;

            return Vector3.Dot(trecho.Rumo, Geometria.SemAltura(rumo)) >= 0f ? trecho : trecho.Invertido();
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

        private static bool Plausivel(TrechoDePista trecho)
        {
            int ida = trecho.FaixasNoSentido;
            int volta = trecho.FaixasContrarias;
            return ida >= 0 && volta >= 0 && ida + volta > 0
                && ida <= MaximoDeFaixas && volta <= MaximoDeFaixas
                && trecho.Canteiro <= CanteiroMaximo
                && trecho.Comprimento >= 1f && trecho.Comprimento <= ComprimentoMaximo;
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
            var ponto = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_ROAD_BOUNDARY_USING_HEADING,
                meio.X, meio.Y, meio.Z, Geometria.HeadingDe(trecho.Direita), ponto);

            beira = achou ? trecho.Lateral(ponto.GetResult<Vector3>()) : 0f;
            return achou && beira > 0f && beira < BeiraMaxima;
        }
    }
}

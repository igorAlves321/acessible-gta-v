using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Lugar em que dá pra pôr o jogador ou o veículo dele.</summary>
    public struct Pouso
    {
        public Vector3 Posicao;

        /// <summary>Rumo da rua, ou null pra manter o que tinha.</summary>
        public float? Rumo;

        public bool NaAgua;
    }

    /// <summary>
    /// Procura onde pousar perto do destino: rua pra veículo, calçada ou lugar
    /// livre a pé, água pra barco. Não move nada, só pergunta ao jogo.
    /// </summary>
    public static class BuscaDePouso
    {
        private const float DistanciaMaximaDaRua = 150f;
        private const float DistanciaMaximaDoLugarLivre = 60f;

        // O marcador pode estar um pouco acima ou abaixo do chão.
        private const float SobraDaAltura = 2f;
        private const float DiferencaAceitaDoMarcador = 5f;

        // Água mais funda que isso acima do chão: a pessoa nada e o carro afunda.
        private const float ProfundidadeQueConta = 1f;

        // Erro do mapa de alturas, que é grosseiro.
        private const float MargemDoMapaDeAlturas = 4f;

        // Opções do native de lugar seguro: não isolado (2), fora de interior (4) e fora da água (8).
        private const int OpcoesDoLugarLivre = 2 | 4 | 8;

        /// <param name="veiculo">O veículo que vai junto, ou null a pé.</param>
        /// <param name="aceitarSegundaOpcao">
        /// False enquanto vale esperar o jogo carregar ruas e calçadas. True aceita
        /// o chão do próprio ponto.
        /// </param>
        public static bool Tentar(DestinoDeTeleporte destino, Vehicle veiculo, bool aceitarSegundaOpcao, out Pouso pouso)
        {
            if (veiculo != null && AndaNaAgua(veiculo.Model))
                return TentarAgua(destino, aceitarSegundaOpcao, out pouso);

            pouso = default(Pouso);
            if (!TentarChaoDoDestino(destino, aceitarSegundaOpcao, out Vector3 chao))
                return veiculo == null && aceitarSegundaOpcao && TentarAgua(destino, true, out pouso);

            if (veiculo != null ? TentarRua(chao, out pouso) : TentarAPe(destino, chao, out pouso))
                return true;

            return aceitarSegundaOpcao && TentarNoProprioPonto(chao, veiculo, out pouso);
        }

        public static bool AndaNaAgua(Model modelo) => modelo.IsBoat || modelo.IsJetSki || modelo.IsSubmarine;

        private static bool TentarChaoDoDestino(DestinoDeTeleporte destino, bool aceitarOutraAltura, out Vector3 chao)
        {
            Vector3 ponto = destino.Posicao;
            chao = ponto;

            if (destino.AlturaConhecida)
            {
                bool achou = Terreno.TentarChao(ponto + new Vector3(0f, 0f, SobraDaAltura), out float altura);
                if (achou && Math.Abs(altura - ponto.Z) <= DiferencaAceitaDoMarcador)
                {
                    chao.Z = altura;
                    return true;
                }

                if (!aceitarOutraAltura)
                    return false;
            }

            List<float> superficies = Terreno.Superficies(ponto);
            if (superficies.Count == 0)
                return false;

            chao.Z = EscolherSuperficie(ponto, superficies);
            return true;
        }

        /// <summary>
        /// A superfície na altura da rua mais perto, pra não parar num telhado nem
        /// num túnel. Longe de rua (montanha), a mais alta.
        /// </summary>
        private static float EscolherSuperficie(Vector3 ponto, List<float> superficies)
        {
            bool temRua = Terreno.TentarRua(ponto, false, out Vector3 rua, out _)
                && Geometria.Distancia2D(ponto, rua) <= DistanciaMaximaDaRua;
            if (!temRua)
                return superficies[0];

            float melhor = superficies[0];
            foreach (float altura in superficies)
            {
                if (Math.Abs(altura - rua.Z) < Math.Abs(melhor - rua.Z))
                    melhor = altura;
            }

            return melhor;
        }

        private static bool TentarRua(Vector3 chao, out Pouso pouso)
        {
            pouso = default(Pouso);
            if (!Terreno.TentarRua(chao, true, out Vector3 rua, out float rumo)
                || Geometria.Distancia2D(chao, rua) > DistanciaMaximaDaRua)
                return false;

            if (!Terreno.TentarChao(rua + new Vector3(0f, 0f, SobraDaAltura), out float altura))
                return false;

            rua.Z = altura;
            pouso = new Pouso { Posicao = rua, Rumo = rumo };
            return true;
        }

        private static bool TentarAPe(DestinoDeTeleporte destino, Vector3 chao, out Pouso pouso)
        {
            pouso = new Pouso { Posicao = chao };
            if (destino.PontoExato)
                return !EhFundoDeAgua(chao, out _);

            Vector3 livre = World.GetSafeCoordForPed(chao, true, OpcoesDoLugarLivre);
            if (livre == Vector3.Zero)
                livre = World.GetSafeCoordForPed(chao, false, OpcoesDoLugarLivre);

            pouso.Posicao = livre;
            return livre != Vector3.Zero && Geometria.Distancia2D(chao, livre) <= DistanciaMaximaDoLugarLivre;
        }

        private static bool TentarNoProprioPonto(Vector3 chao, Vehicle veiculo, out Pouso pouso)
        {
            pouso = new Pouso { Posicao = chao };
            if (!EhFundoDeAgua(chao, out float superficie))
                return true;

            pouso.Posicao.Z = superficie;
            pouso.NaAgua = true;
            return veiculo == null;
        }

        /// <summary>
        /// O mar também existe debaixo da terra perto da costa, então não basta ter
        /// água. Sem chão carregado, espera; se não carregar, vale o mapa de alturas.
        /// </summary>
        private static bool TentarAgua(DestinoDeTeleporte destino, bool aceitarSemChao, out Pouso pouso)
        {
            Vector3 ponto = destino.Posicao;
            bool temAgua = Agua.TentarNivelSemOndas(ponto, out float superficie);
            List<float> chaos = temAgua ? Terreno.Superficies(ponto) : new List<float>();
            bool aguaLivre = chaos.Count > 0
                ? !chaos.Exists(z => z > superficie)
                : aceitarSemChao && Relevo.MaisAltoEm(ponto) <= superficie + MargemDoMapaDeAlturas;

            ponto.Z = superficie;
            pouso = new Pouso { Posicao = ponto, NaAgua = true };
            return temAgua && aguaLivre;
        }

        private static bool EhFundoDeAgua(Vector3 chao, out float superficie)
        {
            return Agua.TentarNivelSemOndas(chao, out superficie) && superficie - chao.Z > ProfundidadeQueConta;
        }
    }
}

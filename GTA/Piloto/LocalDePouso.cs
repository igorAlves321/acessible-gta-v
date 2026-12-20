using System;
using System.Collections.Generic;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Procura, em volta de um ponto, um chão onde o helicóptero caiba: plano,
    /// seco, sem veículo e que não seja telhado. Testa um lugar por chamada, pra
    /// não pesar no tick.
    /// </summary>
    internal sealed class LocalDePouso
    {
        private const float PassoEntreAneis = 15f;
        private const float RaioDaBusca = 90f;
        private const int LugaresPorAnel = 8;

        // O helicóptero precisa de uns 8 m livres pra cada lado.
        private const float PassoDaPlanura = 4f;
        private const float RaioLivre = 8f;
        private const int PontosPorAnelDaPlanura = 8;
        private const float DesnivelMaximo = 1.5f;

        // Chão mais alto que isso acima da rua vizinha é telhado.
        private const float AlturaDeTelhado = 5f;
        private const float DistanciaDaRuaVizinha = 80f;

        /// <summary>Perto da superfície já conta como água: a busca do chão pode parar nela.</summary>
        private const float MargemDaAgua = 0.2f;

        /// <summary>Tipo de rua do native: qualquer uma, até estrada de terra.</summary>
        private const int QualquerRua = 1;

        /// <summary>
        /// As hélices têm uns 12 m de ponta a ponta: pousar mais perto que isso de quem
        /// espera seria pousar em cima dele. O primeiro anel, a 15 m, já serve.
        /// </summary>
        private const float LongeDeQuemEspera = 14f;

        private readonly IEnumerator<Vector3> _lugares;
        private readonly Vector3? _longeDe;

        /// <param name="longeDe">Onde está quem espera o helicóptero, pra não pousar em cima dele, ou null.</param>
        public LocalDePouso(Vector3 centro, Vector3? longeDe = null)
        {
            _lugares = Geometria.PontosEmVolta(centro, PassoEntreAneis, RaioDaBusca, LugaresPorAnel).GetEnumerator();
            _longeDe = longeDe;
        }

        /// <summary>Não há mais lugar pra testar.</summary>
        public bool Acabou { get; private set; }

        /// <summary>Testa o próximo lugar. True se ele serve.</summary>
        public bool TestarProximo(out Vector3 lugar)
        {
            lugar = Vector3.Zero;
            if (!_lugares.MoveNext())
            {
                Acabou = true;
                return false;
            }

            lugar = _lugares.Current;
            if (_longeDe != null && Geometria.Distancia2D(lugar, _longeDe.Value) < LongeDeQuemEspera)
                return false;
            if (!Relevo.TentarChao(lugar, out float chao))
                return false;

            lugar.Z = chao;
            return EhPlano(lugar) && !EhAgua(lugar) && !EhTelhado(lugar) && !TemVeiculo(lugar);
        }

        private static bool EhPlano(Vector3 lugar)
        {
            foreach (Vector3 ponto in Geometria.PontosEmVolta(lugar, PassoDaPlanura, RaioLivre, PontosPorAnelDaPlanura))
            {
                if (!Relevo.TentarChao(ponto, out float chao) || Math.Abs(chao - lugar.Z) > DesnivelMaximo)
                    return false;
            }

            return true;
        }

        private static bool EhAgua(Vector3 lugar)
        {
            return Agua.TentarSuperficie(lugar + new Vector3(0f, 0f, 2f), out float superficie)
                && superficie > lugar.Z - MargemDaAgua;
        }

        private static bool EhTelhado(Vector3 lugar)
        {
            var saida = new OutputArgument();
            bool achou = Function.Call<bool>(Hash.GET_CLOSEST_VEHICLE_NODE,
                lugar.X, lugar.Y, lugar.Z, saida, QualquerRua, 3f, 0f);
            if (!achou)
                return false;

            Vector3 rua = saida.GetResult<Vector3>();
            return Geometria.Distancia2D(rua, lugar) <= DistanciaDaRuaVizinha && lugar.Z - rua.Z > AlturaDeTelhado;
        }

        private static bool TemVeiculo(Vector3 lugar)
        {
            return Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, lugar.X, lugar.Y, lugar.Z, RaioLivre);
        }
    }
}

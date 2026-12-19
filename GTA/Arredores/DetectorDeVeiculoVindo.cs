using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Acha o veículo que, no rumo e na velocidade de agora, vai passar por cima
    /// do jogador. O que passa do lado, na pista, não conta.
    /// </summary>
    internal sealed class DetectorDeVeiculoVindo
    {
        private const float RaioDeBusca = 60f;
        private const float VelocidadeMinima = 6f; // m/s, uns 22 km/h
        private const float SegundosAteAtropelar = 2.5f;
        private const float FolgaDoCorpo = 0.6f;
        private const float DiferencaDeAlturaMaxima = 3f;

        /// <summary>O mesmo veículo só é avisado de novo depois de passar esse tempo sem ameaçar.</summary>
        private const int CalmaParaAvisarDeNovoMs = 5000;

        private readonly Dictionary<int, int> _ultimaAmeacaPorVeiculo = new Dictionary<int, int>();

        /// <summary>O veículo ainda não avisado que chega primeiro, ou null.</summary>
        public Vehicle AcharNovo(Ped eu, int agora)
        {
            EsquecerAntigos(agora);

            Vehicle maisUrgente = null;
            float menorTempo = float.MaxValue;
            foreach (Vehicle veiculo in World.GetNearbyVehicles(eu.Position, RaioDeBusca))
            {
                if (veiculo == null || !veiculo.Exists() || !VaiAtropelar(veiculo, eu, out float segundos))
                    continue;

                if (_ultimaAmeacaPorVeiculo.ContainsKey(veiculo.Handle))
                {
                    _ultimaAmeacaPorVeiculo[veiculo.Handle] = agora;
                }
                else if (segundos < menorTempo)
                {
                    menorTempo = segundos;
                    maisUrgente = veiculo;
                }
            }

            // Só o devolvido conta como avisado: o segundo carro é falado na próxima varredura.
            if (maisUrgente != null)
                _ultimaAmeacaPorVeiculo[maisUrgente.Handle] = agora;

            return maisUrgente;
        }

        private void EsquecerAntigos(int agora)
        {
            List<int> antigos = _ultimaAmeacaPorVeiculo
                .Where(par => agora - par.Value > CalmaParaAvisarDeNovoMs)
                .Select(par => par.Key)
                .ToList();

            foreach (int veiculo in antigos)
                _ultimaAmeacaPorVeiculo.Remove(veiculo);
        }

        private static bool VaiAtropelar(Vehicle veiculo, Ped eu, out float segundos)
        {
            segundos = 0f;
            if (veiculo.Speed < VelocidadeMinima
                || Math.Abs(veiculo.Position.Z - eu.Position.Z) > DiferencaDeAlturaMaxima)
                return false;

            // Velocidade do veículo vista por quem anda: pega também quem atravessa na frente dele.
            Vector3 velocidade = Geometria.SemAltura(veiculo.Velocity - eu.Velocity);
            Vector3 ateMim = Geometria.SemAltura(eu.Position - veiculo.Position);
            float quadrado = Vector3.Dot(velocidade, velocidade);
            if (quadrado < 1f)
                return false;

            // O momento em que ele passa mais perto, e a que distância passa.
            segundos = Vector3.Dot(ateMim, velocidade) / quadrado;
            if (segundos <= 0f || segundos > SegundosAteAtropelar)
                return false;

            float distanciaDaPassagem = (ateMim - velocidade * segundos).Length();
            return distanciaDaPassagem <= MeiaLargura(veiculo) + FolgaDoCorpo;
        }

        private static float MeiaLargura(Vehicle veiculo)
        {
            var (minimo, maximo) = veiculo.Model.Dimensions;
            return (maximo.X - minimo.X) / 2f;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Acha o veículo que, no rumo e na velocidade de agora, vai bater em você:
    /// no jogador a pé ou no veículo que ele dirige. O que passa do lado, na
    /// pista, não conta. Quem usa diz quão cedo avisar e quais veículos importam.
    /// </summary>
    internal sealed class DetectorDeVeiculoVindo
    {
        private const float RaioDeBusca = 60f;
        private const float DiferencaDeAlturaMaxima = 3f;

        /// <summary>Abaixo disso, em m/s, quase nada muda de um quadro pro outro: não dá pra prever.</summary>
        private const float AproximacaoMinima = 1f;

        /// <summary>O mesmo veículo só é avisado de novo depois de passar esse tempo sem ameaçar.</summary>
        private const int CalmaParaAvisarDeNovoMs = 5000;

        private readonly float _velocidadeMinima;
        private readonly float _segundosAteBater;
        private readonly float _folga;
        private readonly Func<Entity, Vehicle, int, bool> _importa;
        private readonly Dictionary<int, int> _ultimaAmeacaPorVeiculo = new Dictionary<int, int>();

        /// <param name="velocidadeMinima">Veículo mais lento que isso, em m/s, não é avisado.</param>
        /// <param name="segundosAteBater">Só avisa o que chega em até tantos segundos.</param>
        /// <param name="folga">Metros somados às larguras, pra um raspão também contar.</param>
        /// <param name="importa">Filtro extra de quem usa (por exemplo, só de lado ou de trás), com a hora. Pode ser null.</param>
        public DetectorDeVeiculoVindo(float velocidadeMinima, float segundosAteBater, float folga,
            Func<Entity, Vehicle, int, bool> importa = null)
        {
            _velocidadeMinima = velocidadeMinima;
            _segundosAteBater = segundosAteBater;
            _folga = folga;
            _importa = importa;
        }

        /// <summary>O veículo ainda não avisado que chega primeiro, ou null.</summary>
        /// <param name="eu">O jogador a pé, ou o veículo que ele dirige.</param>
        public Vehicle AcharNovo(Entity eu, int agora)
        {
            EsquecerAntigos(agora);

            Vehicle maisUrgente = null;
            float menorTempo = float.MaxValue;
            foreach (Vehicle veiculo in World.GetNearbyVehicles(eu.Position, RaioDeBusca))
            {
                if (veiculo == null || !veiculo.Exists() || veiculo == eu || !VaiBater(veiculo, eu, agora, out float segundos))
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

            // Só o devolvido conta como avisado: o segundo veículo é falado na próxima varredura.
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

        private bool VaiBater(Vehicle veiculo, Entity eu, int agora, out float segundos)
        {
            segundos = 0f;
            if (veiculo.Speed < _velocidadeMinima
                || Math.Abs(veiculo.Position.Z - eu.Position.Z) > DiferencaDeAlturaMaxima
                || (_importa != null && !_importa(eu, veiculo, agora)))
                return false;

            // Velocidade do veículo vista por você: pega também quem atravessa na sua frente.
            Vector3 velocidade = Geometria.SemAltura(veiculo.Velocity - eu.Velocity);
            float quadrado = Vector3.Dot(velocidade, velocidade);
            if (quadrado < AproximacaoMinima * AproximacaoMinima)
                return false;

            if (eu is Vehicle meu)
                return BateNoVeiculo(veiculo, meu, velocidade, out segundos);

            Vector3 ateMim = Geometria.SemAltura(eu.Position - veiculo.Position);

            // O momento em que ele passa mais perto, e a que distância passa.
            segundos = Vector3.Dot(ateMim, velocidade) / quadrado;
            if (segundos <= 0f || segundos > _segundosAteBater)
                return false;

            // A pé, o corpo cabe na folga.
            float distanciaDaPassagem = (ateMim - velocidade * segundos).Length();
            return distanciaDaPassagem <= MeiaLargura(veiculo) + _folga;
        }

        /// <summary>
        /// No veículo, o que bate é o para-choque da frente de quem vem, e ele pode
        /// pegar qualquer ponto da caixa do seu carro, não só o meio.
        /// </summary>
        private bool BateNoVeiculo(Vehicle veiculo, Vehicle meu, Vector3 velocidade, out float segundos)
        {
            Vector3 paraChoque = veiculo.Position
                + Geometria.DirecaoNoChao(veiculo.Velocity) * (Veiculos.Comprimento(veiculo) / 2f);
            return EncontroComACaixa.Entra(meu, paraChoque, velocidade, MeiaLargura(veiculo) + _folga, out segundos)
                && segundos <= _segundosAteBater;
        }

        private static float MeiaLargura(Vehicle veiculo) => Veiculos.Largura(veiculo) / 2f;
    }
}

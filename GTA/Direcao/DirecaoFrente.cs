using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O que tem à frente do carro: lança um teste de colisão na largura dele e
    /// calcula a distância e o tempo até bater.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloEntreTestesMs = 50;
        private const int ValidadeDoTesteMs = 300;

        private ShapeTestHandle _testeFrente;
        private bool _testePendente;
        private Vector3 _testeInicio;
        private Vector3 _testeDirecao;
        private int _proximoTeste;

        private float _tempoAteBater = float.PositiveInfinity;
        private float _distanciaAoObstaculo = float.PositiveInfinity;
        private int _resultadoValidoAte;

        /// <summary>Carro, pessoa ou objeto atingido. Null = parede, ou nada.</summary>
        private Entity _entidadeDaFrente;

        /// <summary>Velocidade do que está à frente, em m/s, no nosso rumo.</summary>
        private float _velocidadeDaFrente;

        private void IniciarTesteDaFrente(Vehicle veiculo, Vector3 frente, float velocidadeFrente)
        {
            var (traseiraBaixa, frenteAlta) = veiculo.Model.Dimensions;
            float meiaLargura = (frenteAlta.X - traseiraBaixa.X) / 2f;
            float raio = Numeros.Limitar(meiaLargura, 0.4f, 1.2f);

            // Começa logo à frente do para-choque, perto da altura do capô.
            float altura = traseiraBaixa.Z + raio + 0.3f;
            _testeInicio = veiculo.GetOffsetPosition(new Vector3(0f, frenteAlta.Y + 0.2f, altura));
            _testeDirecao = frente;

            float alcance = Numeros.Limitar(Math.Max(0f, velocidadeFrente) * (TempoParaAvisar + 0.5f) + 4f, 8f, 80f);
            Vector3 fim = _testeInicio + frente * alcance;

            _testeFrente = ShapeTest.StartTestSweptSphere(_testeInicio, fim, raio,
                IntersectFlags.Map | IntersectFlags.Vehicles | IntersectFlags.Peds | IntersectFlags.Objects,
                veiculo);
            _testePendente = true;
            _proximoTeste = Game.GameTime + IntervaloEntreTestesMs;
        }

        private void LerTesteDaFrente(float velocidadeFrente)
        {
            if (!_testePendente)
                return;

            ShapeTestStatus status = _testeFrente.GetResult(out ShapeTestResult resultado);
            if (status == ShapeTestStatus.NotReady)
                return;

            _testePendente = false;
            if (status != ShapeTestStatus.Ready)
                return;

            _resultadoValidoAte = Game.GameTime + ValidadeDoTesteMs;

            // Chão e rampa (normal apontando pra cima) não contam como obstáculo.
            if (!resultado.DidHit || resultado.SurfaceNormal.Z > 0.7f)
            {
                EsquecerObstaculo();
                return;
            }

            float distancia = Math.Max(0f, Vector3.Dot(resultado.HitPosition - _testeInicio, _testeDirecao));
            float aproximacao = velocidadeFrente;
            if (resultado.TryGetHitEntity(out Entity atingido) && atingido != null && atingido.Exists())
                aproximacao -= Vector3.Dot(atingido.Velocity, _testeDirecao);

            _distanciaAoObstaculo = distancia;
            _entidadeDaFrente = atingido;
            _velocidadeDaFrente = velocidadeFrente - aproximacao;
            _tempoAteBater = aproximacao > 0.3f ? distancia / aproximacao : float.PositiveInfinity;
        }

        private void EsquecerObstaculo()
        {
            _tempoAteBater = float.PositiveInfinity;
            _distanciaAoObstaculo = float.PositiveInfinity;
            _entidadeDaFrente = null;
            _velocidadeDaFrente = 0f;
        }
    }
}

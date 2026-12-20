using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Onde o alvo do guia de manobra está em relação a você, em metros, numa
    /// medida só, pros tons e pra fala dizerem a mesma coisa.
    ///
    /// Frente e lado contam a partir de você: frente positiva é o alvo à frente,
    /// negativa é atrás; lado positivo é o alvo à direita.
    /// </summary>
    public struct MedidaDaManobra
    {
        // Mais perto que isso do ponto, no veículo, já é "no ponto": dá pra parar.
        private const float ChegadaNoVeiculoM = 1.2f;

        // A pé o passo é curto: precisa chegar mais perto.
        private const float ChegadaAPeM = 0.7f;

        /// <summary>Metros até o alvo, pra frente (positivo) ou pra trás (negativo).</summary>
        public float Frente;

        /// <summary>Metros até o alvo, pra direita (positivo) ou pra esquerda (negativo).</summary>
        public float Lado;

        /// <summary>Metros até o alvo, no chão.</summary>
        public float Distancia;

        /// <summary>Se você já está no ponto e pode parar.</summary>
        public bool Chegou;

        /// <summary>Se você está num veículo (as teclas e a ré só valem nele).</summary>
        public bool NoVeiculo;

        /// <summary>
        /// Mede um alvo que é um ponto (marcador, waypoint ou pessoa). No veículo, a
        /// frente é a do veículo; a pé, a da câmera, que é pra onde o W leva.
        /// </summary>
        public static MedidaDaManobra DoPonto(Ped jogador, Vector3 alvo)
        {
            Vehicle veiculo = Veiculos.AtualDe(jogador);
            Vector3 de = veiculo != null ? veiculo.Position : jogador.Position;
            Vector3 adiante = Geometria.DirecaoNoChao(veiculo != null ? veiculo.ForwardVector : GameplayCamera.Direction);
            Vector3 ateOAlvo = Geometria.SemAltura(alvo - de);

            var medida = new MedidaDaManobra
            {
                Frente = Vector3.Dot(adiante, ateOAlvo),
                Lado = Vector3.Dot(Geometria.ADireitaDe(adiante), ateOAlvo),
                Distancia = ateOAlvo.Length(),
                NoVeiculo = veiculo != null,
            };
            medida.Chegou = medida.Distancia <= (medida.NoVeiculo ? ChegadaNoVeiculoM : ChegadaAPeM);
            return medida;
        }

        /// <summary>O alvo está mais atrás do que à frente: no veículo, é dar ré.</summary>
        public bool Atras => Frente < 0f && Math.Abs(Frente) >= Math.Abs(Lado) * 0.5f;
    }
}

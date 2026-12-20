using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Diz quando um ponto que anda em linha reta entra na caixa de um veículo,
    /// vista de cima. Serve pra saber se o para-choque de quem vem de lado ou de
    /// trás vai tocar o seu carro, inclusive perto da frente ou da traseira, onde
    /// um círculo do tamanho da largura não chega.
    /// </summary>
    internal static class EncontroComACaixa
    {
        /// <summary>True se o ponto entra na caixa, aumentada pela folga, em algum momento à frente.</summary>
        /// <param name="ponto">Onde o ponto está agora, no mundo.</param>
        /// <param name="velocidade">Velocidade do ponto vista do veículo (a dele menos a do veículo).</param>
        /// <param name="folga">Metros somados a cada lado da caixa.</param>
        /// <param name="segundos">Quando ele entra; zero se já está dentro.</param>
        public static bool Entra(Vehicle veiculo, Vector3 ponto, Vector3 velocidade, float folga, out float segundos)
        {
            Vector3 frente = Geometria.DirecaoNoChao(veiculo.ForwardVector);
            Vector3 direita = Geometria.ADireitaDe(frente);
            Vector3 relativo = Geometria.SemAltura(ponto - veiculo.Position);

            float meiaLargura = Veiculos.Largura(veiculo) / 2f + folga;
            float meioComprimento = Veiculos.Comprimento(veiculo) / 2f + folga;

            // Em cada eixo do carro, o trecho de tempo em que o ponto está dentro; a caixa é onde os dois se cruzam.
            segundos = 0f;
            if (!TrechoDentro(Vector3.Dot(relativo, direita), Vector3.Dot(velocidade, direita), meiaLargura,
                    out float entraX, out float saiX)
                || !TrechoDentro(Vector3.Dot(relativo, frente), Vector3.Dot(velocidade, frente), meioComprimento,
                    out float entraY, out float saiY))
                return false;

            float entra = Math.Max(entraX, entraY);
            float sai = Math.Min(saiX, saiY);
            if (entra > sai || sai < 0f)
                return false;

            segundos = Math.Max(0f, entra);
            return true;
        }

        /// <summary>De quando a quando |posição + velocidade × t| fica até o limite. False se nunca fica.</summary>
        private static bool TrechoDentro(float posicao, float velocidade, float limite, out float entra, out float sai)
        {
            if (Math.Abs(velocidade) < 0.001f)
            {
                // Parado neste eixo: ou está dentro o tempo todo, ou nunca.
                entra = float.MinValue;
                sai = float.MaxValue;
                return Math.Abs(posicao) <= limite;
            }

            float a = (-limite - posicao) / velocidade;
            float b = (limite - posicao) / velocidade;
            entra = Math.Min(a, b);
            sai = Math.Max(a, b);
            return true;
        }
    }
}

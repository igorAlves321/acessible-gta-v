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

        // Dentro da largura de um veículo alvo, só conta como em cima ou dentro com esta
        // fração dela de folga pro lado: na rampa de um caminhão, a roda não pode sobrar.
        private const float FracaoDaLarguraPraChegar = 0.6f;

        // Nunca menos que isso de folga pro lado, nem num veículo estreito.
        private const float FolgaMinimaDoLadoM = 0.5f;

        // Abaixo disso o alvo está parado: velocidade relativa não interessa.
        private const float AlvoAndandoMs = 2f;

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

        /// <summary>Se o alvo é um veículo, medido pelo tamanho dele.</summary>
        public bool AlvoEhVeiculo;

        /// <summary>Se o alvo é um veículo e você está noutro: aí o ângulo entre os dois importa.</summary>
        public bool TemAngulo;

        /// <summary>Graus entre a sua frente e a do veículo alvo. Positivo = você aponta mais pra direita que ele.</summary>
        public float Angulo;

        /// <summary>Se o veículo alvo está andando.</summary>
        public bool AlvoAndando;

        /// <summary>
        /// Metros por segundo que você anda a mais que o veículo alvo, na direção dele.
        /// Positivo = você chega mais perto vindo de trás.
        /// </summary>
        public float VelocidadeRelativa;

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

        /// <summary>
        /// Mede um veículo alvo pelo tamanho dele: atrás dele, a medida vai até o meio
        /// da traseira (pra subir na rampa ou entrar no baú); do lado, até a linha do
        /// meio dele (pra emparelhar com um trem); na frente, até o meio da frente.
        /// Chega quando você está em cima ou dentro dele.
        /// </summary>
        public static MedidaDaManobra DoVeiculo(Ped jogador, Vehicle alvo)
        {
            Entity eu = Corpo.De(jogador);
            var (minimo, maximo) = alvo.Model.Dimensions;
            Vector3 meuLugar = alvo.GetPositionOffset(eu.Position);

            // O ponto da linha do meio do alvo mais perto de você, ao longo do comprimento dele.
            float aoLongo = Numeros.Limitar(meuLugar.Y, minimo.Y, maximo.Y);
            Vector3 pontoDoAlvo = alvo.GetOffsetPosition(new Vector3(0f, aoLongo, 0f));

            MedidaDaManobra medida = DoPonto(jogador, pontoDoAlvo);
            medida.AlvoEhVeiculo = true;

            float folgaDoLado = Math.Max(FolgaMinimaDoLadoM, (maximo.X - minimo.X) / 2f * FracaoDaLarguraPraChegar);
            medida.Chegou = meuLugar.Y >= minimo.Y && meuLugar.Y <= maximo.Y && Math.Abs(meuLugar.X) <= folgaDoLado;

            Vector3 frenteDoAlvo = Geometria.DirecaoNoChao(alvo.ForwardVector);
            medida.AlvoAndando = alvo.Speed >= AlvoAndandoMs;
            medida.VelocidadeRelativa = Vector3.Dot(eu.Velocity - alvo.Velocity, frenteDoAlvo);

            Vehicle meuVeiculo = Veiculos.AtualDe(jogador);
            medida.TemAngulo = meuVeiculo != null;
            if (medida.TemAngulo)
                medida.Angulo = Geometria.GrausPraDireita(frenteDoAlvo, Geometria.DirecaoNoChao(meuVeiculo.ForwardVector));

            return medida;
        }

        /// <summary>O alvo está mais atrás do que à frente: no veículo, é dar ré.</summary>
        public bool Atras => Frente < 0f && Math.Abs(Frente) >= Math.Abs(Lado) * 0.5f;
    }
}

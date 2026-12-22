using System;
using System.Collections.Generic;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Um veículo no caminho, do jeito que a conta da velocidade precisa.</summary>
    internal struct Obstaculo
    {
        public Vector3 Posicao;
        public Vector3 Velocidade;
        public float MeioComprimento;
    }

    /// <summary>
    /// A maior velocidade que ainda deixa frear a tempo da esquina e do carro da frente,
    /// como faz quem joga: pé no fundo na reta e freio antes da curva. Só faz contas.
    /// </summary>
    internal static class VelocidadeSegura
    {
        /// <summary>Freada forte que um carro comum do jogo aguenta sem escorregar, em m/s².</summary>
        private const float FreadaMs2 = 7f;

        private const float GravidadeMs2 = 9.8f;

        /// <summary>A parte da aderência do carro usada na curva: no limite dela, ele abre e pega o poste.</summary>
        private const float ParteDaAderencia = 0.5f;

        /// <summary>A curva é medida com pontos a essa quantidade de passos pra cada lado.</summary>
        private const int PassosDoArco = 2;

        private const float MinimaNaCurvaMs = 7f;

        /// <summary>Com alguém parado na frente, ainda anda: é o jogo que faz o contorno.</summary>
        private const float MinimaAtrasDeCarroMs = 6f;

        /// <summary>Um pouco mais rápido que o da frente, pra chegar nele e ultrapassar.</summary>
        private const float SobraPraPassarMs = 4f;

        /// <summary>Espaço entre os lados dos dois carros. Mais que isso, passam sem encostar.</summary>
        private const float FolgaDoLadoM = 1.5f;

        private const float FolgaDaFrenteM = 4f;
        private const float OutroAndarM = 5f;

        /// <summary>Mais pro lado que isso, o carro não está nesta rua, e a faixa dele não diz nada.</summary>
        private const float LadoMaximoM = 15f;

        /// <param name="rua">Pontos a cada passoM, o primeiro no carro.</param>
        /// <param name="aderencia">A do jogo, em vezes o peso do carro.</param>
        public static float NasCurvas(IReadOnlyList<Vector3> rua, float passoM, float aderencia)
        {
            float lateral = aderencia * ParteDaAderencia * GravidadeMs2;
            float limite = float.MaxValue;
            for (int i = PassosDoArco; i + PassosDoArco < rua.Count; i++)
            {
                float raio = Raio(rua[i - PassosDoArco], rua[i], rua[i + PassosDoArco]);
                float naCurva = Math.Max(MinimaNaCurvaMs, (float)Math.Sqrt(lateral * raio));
                limite = Math.Min(limite, Permitida(naCurva, (i - PassosDoArco) * passoM));
            }

            return limite;
        }

        /// <summary>Depois do último ponto ninguém sabe o que vem: chega lá na velocidade de esquina.</summary>
        public static float NoFimDaRua(int pontos, float passoM, float naEsquina) =>
            Permitida(naEsquina, Math.Max(0, pontos - 1) * passoM);

        public static float AtrasDosOutros(IReadOnlyList<Vector3> rua, float passoM, Vector3 aqui,
            float meiaLargura, float meioComprimento, IEnumerable<Obstaculo> outros)
        {
            float limite = float.MaxValue;
            if (rua.Count < 2)
                return limite;

            // A rota passa no meio da rua, e o carro anda na faixa: a linha dele é a rota deslocada.
            Vector3 rumo = Geometria.DirecaoNoChao(rua[1] - rua[0]);
            float lado = Vector3.Dot(Geometria.SemAltura(aqui - rua[0]), Geometria.ADireitaDe(rumo));
            if (Math.Abs(lado) > LadoMaximoM)
                return limite;

            foreach (Obstaculo outro in outros)
            {
                if (!NoCaminho(rua, lado, outro.Posicao, meiaLargura * 2f + FolgaDoLadoM, out float metros, out Vector3 rumoLa))
                    continue;

                float espaco = metros * passoM - meioComprimento - outro.MeioComprimento - FolgaDaFrenteM;
                float deles = Math.Max(0f, Vector3.Dot(outro.Velocidade, rumoLa));
                limite = Math.Min(limite, Math.Max(MinimaAtrasDeCarroMs, Permitida(deles, espaco) + SobraPraPassarMs));
            }

            return limite;
        }

        /// <summary>A maior velocidade de agora que ainda baixa até a pedida nessa distância.</summary>
        private static float Permitida(float la, float metros) =>
            (float)Math.Sqrt(la * la + 2f * FreadaMs2 * Math.Max(0f, metros));

        /// <param name="passos">Quantos passos da rua até ele, com a parte quebrada.</param>
        private static bool NoCaminho(IReadOnlyList<Vector3> rua, float lado, Vector3 ponto, float largura,
            out float passos, out Vector3 rumo)
        {
            for (int i = 0; i + 1 < rua.Count; i++)
            {
                rumo = Geometria.DirecaoNoChao(rua[i + 1] - rua[i]);
                Vector3 desde = ponto - rua[i];
                float comprimento = Geometria.Distancia2D(rua[i], rua[i + 1]);
                float avanco = Vector3.Dot(Geometria.SemAltura(desde), rumo);
                if (avanco < 0f || avanco > comprimento || Math.Abs(desde.Z) > OutroAndarM)
                    continue;
                if (Math.Abs(Vector3.Dot(Geometria.SemAltura(desde), Geometria.ADireitaDe(rumo)) - lado) > largura)
                    continue;

                passos = i + avanco / Math.Max(comprimento, 1f);
                return true;
            }

            passos = 0f;
            rumo = Vector3.Zero;
            return false;
        }

        /// <summary>O raio da roda que passa pelos três pontos. Em linha reta, enorme.</summary>
        private static float Raio(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = Geometria.SemAltura(b - a);
            Vector3 ac = Geometria.SemAltura(c - a);
            float dobroDaArea = Math.Abs(ab.X * ac.Y - ab.Y * ac.X);
            if (dobroDaArea < 0.01f)
                return float.MaxValue / 1e6f;
            return ab.Length() * ac.Length() * Geometria.Distancia2D(b, c) / (2f * dobroDaArea);
        }
    }
}

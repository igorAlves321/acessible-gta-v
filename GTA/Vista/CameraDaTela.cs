using System;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A câmera que o jogo está mostrando agora, seja ela qual for: a de sempre,
    /// a do celular, a da luneta ou a de uma missão (helicóptero, óculos). O jogo
    /// diz onde ela está, pra onde aponta e quanto ela abre; o resto são contas
    /// pra saber onde um ponto aparece na tela.
    /// </summary>
    internal struct CameraDaTela
    {
        // A tela do jogo costuma ser 16:9. O campo que o jogo dá é o de cima a baixo.
        private const float ProporcaoDaTela = 16f / 9f;

        // Rotação no padrão do jogo: X é o sobe e desce, Z é o vira pros lados.
        private const int OrdemDaRotacao = 2;

        // Campo de visão estranho (cena trocando de câmera): fica num valor comum.
        private const float CampoPadraoGraus = 50f;

        public Vector3 Posicao;
        public Vector3 Frente;
        public Vector3 Direita;
        public Vector3 Cima;

        /// <summary>Metade do campo de visão, de cima a baixo, em graus.</summary>
        public float MeioCampoVertical;

        /// <summary>Metade do campo de visão, de um lado ao outro, em graus.</summary>
        public float MeioCampoHorizontal;

        public static CameraDaTela Agora()
        {
            Vector3 rotacao = Function.Call<Vector3>(Hash.GET_FINAL_RENDERED_CAM_ROT, OrdemDaRotacao);
            float campo = Function.Call<float>(Hash.GET_FINAL_RENDERED_CAM_FOV);
            if (campo < 1f || campo > 170f)
                campo = CampoPadraoGraus;

            double sobe = rotacao.X * Math.PI / 180.0;
            double vira = rotacao.Z * Math.PI / 180.0;
            var frente = new Vector3(
                (float)(-Math.Sin(vira) * Math.Cos(sobe)),
                (float)(Math.Cos(vira) * Math.Cos(sobe)),
                (float)Math.Sin(sobe));
            var direita = new Vector3((float)Math.Cos(vira), (float)Math.Sin(vira), 0f);

            double meioVertical = campo / 2.0 * Math.PI / 180.0;
            return new CameraDaTela
            {
                Posicao = Function.Call<Vector3>(Hash.GET_FINAL_RENDERED_CAM_COORD),
                Frente = frente,
                Direita = direita,
                Cima = Vector3.Cross(direita, frente),
                MeioCampoVertical = campo / 2f,
                MeioCampoHorizontal = (float)(Math.Atan(Math.Tan(meioVertical) * ProporcaoDaTela) * 180.0 / Math.PI),
            };
        }

        /// <summary>
        /// Em quantos graus o ponto está à direita e acima do centro da tela.
        /// False se ele está atrás da câmera.
        /// </summary>
        public bool AnguloAte(Vector3 ponto, out float grausADireita, out float grausAcima)
        {
            Vector3 ate = ponto - Posicao;
            float x = Vector3.Dot(ate, Direita);
            float y = Vector3.Dot(ate, Frente);
            float z = Vector3.Dot(ate, Cima);

            grausADireita = (float)(Math.Atan2(x, y) * 180.0 / Math.PI);
            grausAcima = (float)(Math.Atan2(z, Math.Sqrt(x * x + y * y)) * 180.0 / Math.PI);
            return y > 0f;
        }

        /// <summary>O ponto aparece na tela (sem contar o que está na frente dele).</summary>
        public bool NoQuadro(float grausADireita, float grausAcima) =>
            Math.Abs(grausADireita) <= MeioCampoHorizontal && Math.Abs(grausAcima) <= MeioCampoVertical;

        /// <summary>Quanto o ponto se afasta do centro, em graus, juntando os dois eixos.</summary>
        public static float DistanciaDoCentro(float grausADireita, float grausAcima) =>
            (float)Math.Sqrt(grausADireita * grausADireita + grausAcima * grausAcima);
    }
}

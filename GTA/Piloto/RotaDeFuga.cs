using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Escolhe pra que rua fugir: longe dos policiais e do lugar onde eles procuram, e de
    /// preferência pra frente, porque dar meia-volta é passar por quem vem atrás.
    /// </summary>
    internal static class RotaDeFuga
    {
        private const int Direcoes = 12;
        private static readonly float[] DistanciasM = { 450f, 800f };

        /// <summary>O esconderijo é perto: a polícia já perdeu de vista, correr longe chamaria atenção de outra viatura.</summary>
        private static readonly float[] DistanciasDoEsconderijoM = { 200f, 350f };

        /// <summary>A rua mais perto está mais longe que isso: ali é mar ou mato.</summary>
        private const float RuaLongeM = 150f;

        // Quanto vale cada coisa, em metros de distância de um policial.
        private const float ValorDeSeguirEmFrente = 350f;

        /// <summary>Escondendo, o carro já não corre: virar pra trás custa pouco, desde que longe da polícia.</summary>
        private const float ValorDeSeguirEmFrenteNoEsconderijo = 100f;
        private const float ValorDeUmPolicialNoCaminho = 600f;
        private const float ParteDaDistanciaDaBusca = 0.3f;

        /// <summary>Mais longe que isso, todo policial está longe o bastante.</summary>
        private const float PolicialLongeM = 600f;

        /// <summary>Um policial a menos disso, pro lado da rua, já fecha o caminho.</summary>
        private const float PolicialNoCaminhoM = 250f;

        /// <returns>Null se o jogo não achou rua nenhuma.</returns>
        public static Vector3? Escolher(Vehicle veiculo, IReadOnlyCollection<Vector3> policiais, Vector3 centroDaBusca) =>
            Melhor(veiculo, policiais, centroDaBusca, DistanciasM, ValorDeSeguirEmFrente);

        /// <summary>Uma rua perto e quieta, longe dos policiais e de onde eles procuram, pra parar e esperar.</summary>
        /// <returns>Null se o jogo não achou rua nenhuma.</returns>
        public static Vector3? EscolherEsconderijo(Vehicle veiculo, IReadOnlyCollection<Vector3> policiais, Vector3 centroDaBusca) =>
            Melhor(veiculo, policiais, centroDaBusca, DistanciasDoEsconderijoM, ValorDeSeguirEmFrenteNoEsconderijo);

        private static Vector3? Melhor(Vehicle veiculo, IReadOnlyCollection<Vector3> policiais, Vector3 centroDaBusca,
            float[] distancias, float valorDeSeguirEmFrente)
        {
            Vector3 aqui = veiculo.Position;
            Vector3? melhor = null;
            float maiorNota = float.MinValue;
            foreach (float distancia in distancias)
            {
                for (int i = 0; i < Direcoes; i++)
                {
                    Vector3 alvo = aqui + Geometria.DirecaoDoHeading(360f / Direcoes * i) * distancia;
                    if (!Terreno.TentarRua(alvo, false, out Vector3 rua, out _) || Geometria.Distancia2D(rua, alvo) > RuaLongeM)
                        continue;

                    float nota = Nota(aqui, Geometria.DirecaoNoChao(veiculo.ForwardVector), rua, policiais, centroDaBusca,
                        valorDeSeguirEmFrente);
                    if (nota <= maiorNota)
                        continue;
                    maiorNota = nota;
                    melhor = rua;
                }
            }

            return melhor;
        }

        private static float Nota(Vector3 aqui, Vector3 frente, Vector3 rua, IReadOnlyCollection<Vector3> policiais,
            Vector3 centroDaBusca, float valorDeSeguirEmFrente)
        {
            Vector3 rumo = Geometria.DirecaoNoChao(rua - aqui);
            float nota = Vector3.Dot(rumo, frente) * valorDeSeguirEmFrente
                + Math.Min(PolicialLongeM, Geometria.Distancia2D(rua, centroDaBusca)) * ParteDaDistanciaDaBusca;

            float maisPerto = PolicialLongeM;
            foreach (Vector3 policial in policiais)
            {
                maisPerto = Math.Min(maisPerto, Geometria.Distancia2D(rua, policial));
                float ate = Geometria.Distancia2D(aqui, policial);
                float noCaminho = Vector3.Dot(rumo, Geometria.DirecaoNoChao(policial - aqui));
                if (ate < PolicialNoCaminhoM && noCaminho > 0f)
                    nota -= noCaminho * ValorDeUmPolicialNoCaminho * (1f - ate / PolicialNoCaminhoM);
            }

            return nota + maisPerto;
        }

        /// <summary>Tem policial logo à frente do carro, no caminho dele.</summary>
        public static bool PolicialNaFrente(Vehicle veiculo, IEnumerable<Vector3> policiais, float alcanceM)
        {
            foreach (Vector3 policial in policiais)
            {
                Geometria.LadoDoAlvo(veiculo, policial, out float frente, out _);
                if (frente > CossenoDaFrente && Geometria.Distancia2D(veiculo.Position, policial) < alcanceM)
                    return true;
            }

            return false;
        }

        /// <summary>Uns 25 graus pra cada lado.</summary>
        private const float CossenoDaFrente = 0.9f;
    }
}

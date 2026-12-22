using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O "corpo" do jogador no mundo: ele mesmo a pé, ou o veículo em que está.</summary>
    public static class Corpo
    {
        /// <summary>Acima disso do chão, a altura é de queda ou pulo e não serve pra achar os pés.</summary>
        private const float AlturaMaximaEmPe = 3f;

        private const float AlturaDoPeito = 1.0f;

        /// <summary>Mais alto que isso do chão, a pessoa está voando ou caindo.</summary>
        private const float AlturaMaximaNoChao = 5f;

        public static Entity De(Ped pessoa) => (Entity)Veiculos.AtualDe(pessoa) ?? pessoa;

        /// <summary>Se a pessoa está num lugar que o jogo trata como interior.</summary>
        public static bool EmInterior(Ped pessoa) => Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, pessoa) != 0;

        /// <summary>Se o ponto fica dentro de um prédio em que dá pra entrar.</summary>
        public static bool EhInterior(Vector3 ponto) =>
            Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, ponto.X, ponto.Y, ponto.Z) != 0;

        /// <summary>Voando ou caindo, sozinha ou no veículo.</summary>
        public static bool NoAr(Ped pessoa)
        {
            // Na água a altura é até o fundo, então só vale em terra.
            Entity corpo = De(pessoa);
            return !corpo.IsInWater && corpo.HeightAboveGround > AlturaMaximaNoChao;
        }

        /// <summary>Altura (Z) do chão debaixo da pessoa.</summary>
        public static float AlturaDosPes(Ped pessoa)
        {
            float altura = pessoa.HeightAboveGround;
            bool confiavel = altura > 0f && altura < AlturaMaximaEmPe;
            return pessoa.Position.Z - (confiavel ? altura : 1f);
        }

        /// <summary>Ponto na altura do peito, de onde saem as sondas de parede.</summary>
        public static Vector3 Peito(Ped pessoa) => NaAltura(pessoa, AlturaDoPeito);

        /// <summary>Ponto no eixo da pessoa, a tantos metros dos pés.</summary>
        public static Vector3 NaAltura(Ped pessoa, float metrosDosPes)
        {
            Vector3 posicao = pessoa.Position;
            return new Vector3(posicao.X, posicao.Y, AlturaDosPes(pessoa) + metrosDosPes);
        }
    }
}

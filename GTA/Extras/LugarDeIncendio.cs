using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Diz se um ponto do mapa serve pra um incêndio no mato: no campo, fora da
    /// cidade, em chão de terra ou de planta, sem água e fora da rua. Só responde
    /// onde o cenário já carregou; onde não carregou, a resposta é não.
    /// </summary>
    public static class LugarDeIncendio
    {
        // O raio desce do pouco acima ao pouco abaixo do chão, pra ler o material dele e não o de um galho.
        private const float FolgaDoRaio = 1.5f;

        // IS_POINT_ON_ROAD pode olhar com a largura de um veículo; aqui é só o ponto.
        private const int SemVeiculo = 0;

        /// <summary>Chão que pega fogo. Pedra, asfalto, concreto e areia de praia ficam de fora.</summary>
        private static readonly HashSet<MaterialHash> ChaoQueQueima = new HashSet<MaterialHash>
        {
            MaterialHash.Grass,
            MaterialHash.GrassLong,
            MaterialHash.GrassShort,
            MaterialHash.Bushes,
            MaterialHash.Leaves,
            MaterialHash.Twigs,
            MaterialHash.Woodchips,
            MaterialHash.Soil,
            MaterialHash.DirtTrack,
            MaterialHash.MudHard,
            MaterialHash.ClayHard,
            MaterialHash.SandCompact,
        };

        private static int? _hashDoCampo;

        /// <summary>O jogo divide o mapa em "city" e "countryside".</summary>
        private static int HashDoCampo => _hashDoCampo ??= Game.GenerateHash("countryside");

        /// <summary>True se dá pra acender fogo no chão debaixo do ponto. O chão vem em <paramref name="chao"/>.</summary>
        public static bool TentarChao(Vector3 ponto, out Vector3 chao)
        {
            chao = Vector3.Zero;
            if (!NoCampo(ponto) || !Relevo.TentarChao(ponto, out float altura))
                return false;

            chao = new Vector3(ponto.X, ponto.Y, altura);
            return !DebaixoDagua(chao) && !NaRua(chao) && ChaoDeMato(chao);
        }

        private static bool NoCampo(Vector3 ponto)
        {
            return Function.Call<int>(Hash.GET_HASH_OF_MAP_AREA_AT_COORDS, ponto.X, ponto.Y, ponto.Z) == HashDoCampo;
        }

        private static bool DebaixoDagua(Vector3 chao)
        {
            return Agua.TentarNivelSemOndas(chao, out float nivel) && nivel > chao.Z;
        }

        private static bool NaRua(Vector3 chao)
        {
            return Function.Call<bool>(Hash.IS_POINT_ON_ROAD, chao.X, chao.Y, chao.Z, SemVeiculo);
        }

        private static bool ChaoDeMato(Vector3 chao)
        {
            RaycastResult raio = World.Raycast(chao + Vector3.WorldUp * FolgaDoRaio,
                chao - Vector3.WorldUp * FolgaDoRaio, IntersectFlags.Map);
            return raio.DidHit && ChaoQueQueima.Contains(raio.MaterialHash);
        }
    }
}

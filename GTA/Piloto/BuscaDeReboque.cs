using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Onde fica o engate do caminhão e o do reboque, e qual reboque parado está
    /// mais perto. Só pergunta ao jogo; quem dirige é o EngatarReboque.
    /// </summary>
    internal static class BuscaDeReboque
    {
        // Nomes dos ossos de engate nos modelos do jogo: o do cavalo mecânico e o do reboque.
        private const string OssoDoCaminhao = "attach_female";
        private const string OssoDoReboque = "attach_male";

        private const float RaioDeBusca = 50f; // metros

        /// <summary>Metros a mais pra achar quem puxa um reboque da borda da busca: o reboque é comprido.</summary>
        private const float AlcanceDoPuxador = 30f;

        /// <summary>Mais rápido que isso, em m/s, o reboque está sendo puxado por alguém.</summary>
        private const float ReboqueParado = 0.5f;

        /// <summary>Onde o caminhão engata, ou null se ele não puxa reboque.</summary>
        public static Vector3? EngateDoCaminhao(Vehicle caminhao)
        {
            EntityBone osso = caminhao.Bones[OssoDoCaminhao];
            return osso.IsValid ? osso.Position : (Vector3?)null;
        }

        /// <summary>O engate do reboque; sem o osso, a ponta da frente do modelo.</summary>
        public static Vector3 EngateDoReboque(Vehicle reboque)
        {
            EntityBone osso = reboque.Bones[OssoDoReboque];
            if (osso.IsValid)
                return osso.Position;

            var (_, maximo) = reboque.Model.Dimensions;
            return reboque.GetOffsetPosition(new Vector3(0f, maximo.Y, 0f));
        }

        public static bool TemReboque(Vehicle caminhao) =>
            Function.Call<bool>(Hash.IS_VEHICLE_ATTACHED_TO_TRAILER, caminhao);

        /// <summary>O reboque parado e solto com o engate mais perto do engate do caminhão, ou null.</summary>
        public static Vehicle MaisPerto(Vehicle caminhao, Vector3 engate)
        {
            Vehicle[] perto = World.GetNearbyVehicles(caminhao.Position, RaioDeBusca + AlcanceDoPuxador);
            HashSet<int> presos = ReboquesPresos(perto);
            Vehicle escolhido = null;
            float menor = float.MaxValue;
            foreach (Vehicle outro in perto)
            {
                if (outro == caminhao || !outro.Exists() || !outro.IsTrailer || outro.Speed > ReboqueParado
                    || presos.Contains(outro.Handle) || caminhao.Position.DistanceTo(outro.Position) > RaioDeBusca)
                    continue;

                float distancia = engate.DistanceTo(EngateDoReboque(outro));
                if (distancia < menor)
                {
                    menor = distancia;
                    escolhido = outro;
                }
            }

            return escolhido;
        }

        /// <summary>
        /// Os reboques que algum veículo da lista já puxa. Parado num posto, o
        /// reboque de outro caminhão não anda, mas não é pra levar.
        /// </summary>
        private static HashSet<int> ReboquesPresos(Vehicle[] veiculos)
        {
            var presos = new HashSet<int>();
            foreach (Vehicle veiculo in veiculos)
            {
                if (!veiculo.Exists() || veiculo.IsTrailer || !TemReboque(veiculo))
                    continue;

                var reboque = new OutputArgument();
                if (Function.Call<bool>(Hash.GET_VEHICLE_TRAILER_VEHICLE, veiculo, reboque))
                    presos.Add(reboque.GetResult<int>());
            }

            return presos;
        }

        /// <param name="raio">Distância máxima entre os dois engates que o jogo aceita.</param>
        public static void Engatar(Vehicle caminhao, Vehicle reboque, float raio)
        {
            Function.Call(Hash.ATTACH_VEHICLE_TO_TRAILER, caminhao, reboque, raio);
        }
    }
}

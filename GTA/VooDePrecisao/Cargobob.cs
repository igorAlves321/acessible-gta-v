using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O gancho e o ímã do Cargobob, pelas natives do jogo. Não fala nada:
    /// quem usa decide o que dizer.
    /// </summary>
    internal static class Cargobob
    {
        // Os tipos de corda de CREATE_PICK_UP_ROPE_FOR_CARGOBOB.
        private const int CordaComGancho = 0;

        /// <summary>Sem osso: o jogo prende a carga no ponto padrão dela.</summary>
        private const int SemOsso = -1;

        private static readonly VehicleHash[] Modelos =
        {
            VehicleHash.Cargobob, VehicleHash.Cargobob2, VehicleHash.Cargobob3, VehicleHash.Cargobob4,
        };

        /// <summary>Um helicóptero que pode ter gancho ou ímã.</summary>
        public static bool Eh(Vehicle veiculo)
        {
            return veiculo != null && veiculo.Exists() && veiculo.Type == VehicleType.Helicopter
                && (Array.IndexOf(Modelos, (VehicleHash)veiculo.Model.Hash) >= 0 || TemGancho(veiculo) || TemIma(veiculo));
        }

        public static bool TemGancho(Vehicle cargobob) =>
            Function.Call<bool>(Hash.DOES_CARGOBOB_HAVE_PICK_UP_ROPE, cargobob);

        public static bool TemIma(Vehicle cargobob) =>
            Function.Call<bool>(Hash.DOES_CARGOBOB_HAVE_PICKUP_MAGNET, cargobob);

        public static bool TemCorda(Vehicle cargobob) => TemGancho(cargobob) || TemIma(cargobob);

        public static void BaixarGancho(Vehicle cargobob) =>
            Function.Call(Hash.CREATE_PICK_UP_ROPE_FOR_CARGOBOB, cargobob, CordaComGancho);

        public static void Recolher(Vehicle cargobob) =>
            Function.Call(Hash.REMOVE_PICK_UP_ROPE_FOR_CARGOBOB, cargobob);

        /// <summary>O ímã só puxa ligado. Ligar perto da carga evita puxar um carro no caminho.</summary>
        public static void LigarIma(Vehicle cargobob, bool ligado) =>
            Function.Call(Hash.SET_CARGOBOB_PICKUP_MAGNET_ACTIVE, cargobob, ligado);

        /// <summary>Onde está a ponta da corda. Null se não tem corda.</summary>
        public static Vector3? PontaDaCorda(Vehicle cargobob)
        {
            if (!TemCorda(cargobob))
                return null;

            Vector3 ponta = Function.Call<Vector3>(Hash.GET_ATTACHED_PICK_UP_HOOK_POSITION, cargobob);
            return ponta == Vector3.Zero ? (Vector3?)null : ponta;
        }

        /// <summary>O que está preso na corda, veículo ou não. Null se nada.</summary>
        public static Entity Carga(Vehicle cargobob)
        {
            int veiculo = Function.Call<int>(Hash.GET_VEHICLE_ATTACHED_TO_CARGOBOB, cargobob);
            int handle = veiculo != 0 ? veiculo : Function.Call<int>(Hash.GET_ENTITY_ATTACHED_TO_CARGOBOB, cargobob);
            if (handle == 0)
                return null;

            Entity carga = Entity.FromHandle(handle);
            return carga != null && carga.Exists() ? carga : null;
        }

        public static bool Levando(Vehicle cargobob, Entity coisa)
        {
            Entity carga = Carga(cargobob);
            return carga != null && carga.Handle == coisa.Handle;
        }

        /// <summary>
        /// Prende um veículo no gancho. Só pra quando a ponta já encostou nele e o
        /// jogo não prendeu sozinho: assim o gancho não "pula" de longe.
        /// </summary>
        public static void Prender(Vehicle cargobob, Vehicle carga) =>
            Function.Call(Hash.ATTACH_VEHICLE_TO_CARGOBOB, cargobob, carga, SemOsso, 0f, 0f, 0f);

        public static void Soltar(Vehicle cargobob, Entity carga)
        {
            if (carga is Vehicle veiculo)
                Function.Call(Hash.DETACH_VEHICLE_FROM_CARGOBOB, cargobob, veiculo);
            else
                Function.Call(Hash.DETACH_ENTITY_FROM_CARGOBOB, cargobob, carga);

            // O ímã ligado pegaria a carga de novo na hora.
            if (TemIma(cargobob))
                LigarIma(cargobob, false);
        }

        /// <summary>"Sedan" pra um veículo, "objeto" pro resto.</summary>
        public static string NomeDaCarga(Entity carga) =>
            carga is Vehicle veiculo ? Veiculos.Nome(veiculo) : Texto.De("objeto");
    }
}

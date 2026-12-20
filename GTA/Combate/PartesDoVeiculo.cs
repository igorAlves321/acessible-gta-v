using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Onde mirar num veículo: quem dirige, o rotor de trás do helicóptero, o meio dele,
    /// o motor e os pneus. De cima pra baixo, pra que trocar seja subir ou descer.
    /// </summary>
    public static class PartesDoVeiculo
    {
        public const string ChaveDoMeio = "meio";

        // Nomes dos ossos do modelo e o número que IS_VEHICLE_TYRE_BURST usa pra cada roda (NativeDB).
        // Moto e bicicleta usam os da esquerda. As rodas do meio extras o native não alcança.
        private static readonly KeyValuePair<string, int>[] Rodas =
        {
            new KeyValuePair<string, int>("wheel_lf", 0),
            new KeyValuePair<string, int>("wheel_rf", 1),
            new KeyValuePair<string, int>("wheel_lm1", 2),
            new KeyValuePair<string, int>("wheel_rm1", 3),
            new KeyValuePair<string, int>("wheel_lr", 4),
            new KeyValuePair<string, int>("wheel_rr", 5),
        };

        private const string OssoDoMotor = "engine";
        private const string OssoDoRotorDeTras = "rotor_rear";

        public static readonly ParteDaCoisa[] Todas =
        {
            new ParteDaCoisa("motorista", NomeDeQuemDirige, 1f, QuemDirige),
            new ParteDaCoisa("rotor", _ => Texto.De("rotor de trás"), 0.85f, RotorDeTras),
            new ParteDaCoisa(ChaveDoMeio, _ => Texto.De("meio do veículo"), 0.6f, (coisa, _) => new[] { coisa.Entidade.Position }),
            new ParteDaCoisa("motor", _ => Texto.De("motor"), 0.4f, Motor),
            new ParteDaCoisa("pneus", _ => Texto.De("pneus"), 0.1f, PneusInteiros),
        };

        /// <summary>Quantos pneus estão furados, dos que o jogo deixa conferir.</summary>
        public static int PneusFurados(Vehicle veiculo) =>
            Rodas.Count(roda => veiculo.Bones.Contains(roda.Key) && Furado(veiculo, roda.Value));

        private static string NomeDeQuemDirige(CoisaNaMira coisa) =>
            coisa.Veiculo != null && coisa.Veiculo.IsAircraft ? Texto.De("piloto") : Texto.De("motorista");

        private static IEnumerable<Vector3> QuemDirige(CoisaNaMira coisa, Ped jogador)
        {
            Ped quem = coisa.Veiculo?.Driver;
            if (quem != null && quem.Exists() && !quem.IsDead)
                yield return quem.Bones[Bone.SkelHead].Position;
        }

        // Acertar o rotor de trás derruba o helicóptero mais rápido que acertar o corpo dele.
        private static IEnumerable<Vector3> RotorDeTras(CoisaNaMira coisa, Ped jogador)
        {
            Vehicle veiculo = coisa.Veiculo;
            if (veiculo != null && veiculo.IsHelicopter && veiculo.Bones.Contains(OssoDoRotorDeTras))
                yield return veiculo.Bones[OssoDoRotorDeTras].Position;
        }

        private static IEnumerable<Vector3> Motor(CoisaNaMira coisa, Ped jogador)
        {
            Vehicle veiculo = coisa.Veiculo;
            if (veiculo != null && veiculo.Bones.Contains(OssoDoMotor))
                yield return veiculo.Bones[OssoDoMotor].Position;
        }

        /// <summary>Os pneus ainda inteiros, do mais perto do jogador pro mais longe: furado não precisa de outro tiro.</summary>
        private static IEnumerable<Vector3> PneusInteiros(CoisaNaMira coisa, Ped jogador)
        {
            Vehicle veiculo = coisa.Veiculo;
            if (veiculo == null || veiculo.IsAircraft)
                return Enumerable.Empty<Vector3>();

            Vector3 aqui = jogador.Position;
            return Rodas
                .Where(roda => veiculo.Bones.Contains(roda.Key) && !Furado(veiculo, roda.Value))
                .Select(roda => veiculo.Bones[roda.Key].Position)
                .OrderBy(ponto => aqui.DistanceToSquared(ponto))
                .ToList();
        }

        private static bool Furado(Vehicle veiculo, int numero) =>
            Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, veiculo, numero, false);
    }
}

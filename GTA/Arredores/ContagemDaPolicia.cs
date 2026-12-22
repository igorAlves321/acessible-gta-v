using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Quantos policiais e helicópteros da polícia estão por perto.</summary>
    internal struct ContagemDaPolicia : IEquatable<ContagemDaPolicia>
    {
        /// <summary>Até onde, em metros, um policial a pé ou de carro conta.</summary>
        private const float RaioDosPoliciais = 150f;

        /// <summary>O helicóptero vê de longe e voa alto: conta mais longe.</summary>
        private const float RaioDosHelicopteros = 300f;

        public int Policiais;
        public int Helicopteros;

        public static ContagemDaPolicia Nenhuma => new ContagemDaPolicia();

        public static ContagemDaPolicia Contar(Ped eu)
        {
            Vector3 aqui = eu.Position;
            var contagem = new ContagemDaPolicia { Policiais = Lugares(eu).Count };

            foreach (Vehicle veiculo in World.GetNearbyVehicles(aqui, RaioDosHelicopteros))
            {
                if (EhHelicopteroDaPolicia(veiculo))
                    contagem.Helicopteros++;
            }

            return contagem;
        }

        /// <summary>Onde está cada policial em terra por perto.</summary>
        public static List<Vector3> Lugares(Ped eu)
        {
            var lugares = new List<Vector3>();
            foreach (Ped pessoa in World.GetNearbyPeds(eu.Position, RaioDosPoliciais))
            {
                if (EhPolicialEmTerra(pessoa, eu))
                    lugares.Add(pessoa.Position);
            }

            return lugares;
        }

        /// <summary>Quem está no helicóptero já conta como helicóptero, não como policial.</summary>
        private static bool EhPolicialEmTerra(Ped pessoa, Ped eu)
        {
            return pessoa != null && pessoa.Exists() && !pessoa.IsDead && pessoa != eu
                && !pessoa.IsInHeli && Pessoas.EhDaLei(pessoa);
        }

        private static bool EhHelicopteroDaPolicia(Vehicle veiculo)
        {
            if (veiculo == null || !veiculo.Exists() || veiculo.IsDead || veiculo.ClassType != VehicleClass.Helicopters)
                return false;

            Ped piloto = veiculo.Driver;
            return piloto != null && piloto.Exists() && !piloto.IsDead && Pessoas.EhDaLei(piloto);
        }

        /// <summary>"4 policiais por perto. 1 helicóptero da polícia."</summary>
        public string Descrever()
        {
            string policiais = Policiais == 0
                ? Texto.De("Nenhum policial por perto.")
                : Policiais == 1 ? Texto.De("1 policial por perto.") : Texto.De("{0} policiais por perto.", Policiais);

            if (Helicopteros == 0)
                return policiais;

            return policiais + " " + (Helicopteros == 1
                ? Texto.De("1 helicóptero da polícia.")
                : Texto.De("{0} helicópteros da polícia.", Helicopteros));
        }

        public bool Equals(ContagemDaPolicia outra) => Policiais == outra.Policiais && Helicopteros == outra.Helicopteros;

        public override bool Equals(object obj) => obj is ContagemDaPolicia outra && Equals(outra);

        public override int GetHashCode() => Policiais * 31 + Helicopteros;
    }
}

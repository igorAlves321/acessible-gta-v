using System;
using GTA.Math;

namespace GTA
{
    /// <summary>O modelo de um ped, veículo ou objeto: o hash de verdade, e o resto perguntado ao mundo falso.</summary>
    public struct Model : IEquatable<Model>, GTA.Native.INativeValue
    {
        public Model(int hash) { Hash = hash; }
        public Model(string name) { Hash = Joaat(name); }
        public Model(PedHash hash) { Hash = (int)hash; }
        public Model(WeaponHash hash) { Hash = (int)hash; }
        public Model(VehicleHash hash) { Hash = (int)hash; }

        public int Hash { get; }
        public ulong NativeValue { get => (ulong)(uint)Hash; set { } }

        /// <summary>O hash "joaat" do jogo, igual ao Game.GenerateHash.</summary>
        public static int Joaat(string texto)
        {
            uint h = 0;
            foreach (char c in texto.ToLowerInvariant())
            {
                h += c;
                h += h << 10;
                h ^= h >> 6;
            }
            h += h << 3;
            h ^= h >> 11;
            h += h << 15;
            return unchecked((int)h);
        }

        private bool Perguntar(string nome) => __Stub.Call<bool>(this, "Model." + nome);

        public bool IsValid => Perguntar("IsValid");
        public bool IsInCdImage => Perguntar("IsInCdImage");
        public bool IsLoaded => true;
        public bool IsCollisionLoaded => true;
        public bool IsAmphibiousCar => Perguntar("IsAmphibiousCar");
        public bool IsAmphibiousQuadBike => Perguntar("IsAmphibiousQuadBike");
        public bool IsAmphibiousVehicle => Perguntar("IsAmphibiousVehicle");
        public bool IsAnimalPed => Perguntar("IsAnimalPed");
        public bool IsBicycle => Perguntar("IsBicycle");
        public bool IsBigVehicle => Perguntar("IsBigVehicle");
        public bool IsBike => Perguntar("IsBike");
        public bool IsBlimp => Perguntar("IsBlimp");
        public bool IsBoat => Perguntar("IsBoat");
        public bool IsBus => Perguntar("IsBus");
        public bool IsCar => Perguntar("IsCar");
        public bool IsCargobob => Perguntar("IsCargobob");
        public bool IsDonk => false;
        public bool IsElectricVehicle => false;
        public bool IsEmergencyVehicle => Perguntar("IsEmergencyVehicle");
        public bool IsFemalePed => Perguntar("IsFemalePed");
        public bool IsGangPed => Perguntar("IsGangPed");
        public bool IsHelicopter => Perguntar("IsHelicopter");
        public bool IsHumanPed => Perguntar("IsHumanPed");
        public bool IsJetSki => Perguntar("IsJetSki");
        public bool IsLawEnforcementVehicle => Perguntar("IsLawEnforcementVehicle");
        public bool IsLowrider => false;
        public bool IsMlo => false;
        public bool IsMalePed => Perguntar("IsMalePed");
        public bool IsMotorcycle => Perguntar("IsMotorcycle");
        public bool IsOffRoadVehicle => Perguntar("IsOffRoadVehicle");
        public bool IsPed => Perguntar("IsPed");
        public bool IsPlane => Perguntar("IsPlane");
        public bool IsProp => Perguntar("IsProp");
        public bool IsQuadBike => Perguntar("IsQuadBike");
        public bool IsSubmarine => Perguntar("IsSubmarine");
        public bool IsSubmarineCar => false;
        public bool IsTank => false;
        public bool IsTrain => Perguntar("IsTrain");
        public bool IsTrailer => Perguntar("IsTrailer");
        public bool IsVan => Perguntar("IsVan");
        public bool IsVehicle => Perguntar("IsVehicle");
        public (Vector3 rearBottomLeft, Vector3 frontTopRight) Dimensions => __Stub.Call<(Vector3, Vector3)>(this, "Model.Dimensions");

        public void Request() { }
        public bool Request(int timeout) => true;
        public void RequestCollision() { }
        public bool RequestCollision(int timeout) => true;
        public void MarkAsNoLongerNeeded() { }

        public bool Equals(Model model) => Hash == model.Hash;
        public override bool Equals(object obj) => obj is Model m && Equals(m);
        public static bool operator ==(Model a, Model b) => a.Hash == b.Hash;
        public static bool operator !=(Model a, Model b) => a.Hash != b.Hash;
        public static implicit operator int(Model m) => m.Hash;
        public static implicit operator PedHash(Model m) => (PedHash)m.Hash;
        public static implicit operator WeaponHash(Model m) => (WeaponHash)(uint)m.Hash;
        public static implicit operator VehicleHash(Model m) => (VehicleHash)(uint)m.Hash;
        public static implicit operator Model(int h) => new Model(h);
        public static implicit operator Model(string n) => new Model(n);
        public static implicit operator Model(PedHash h) => new Model(h);
        public static implicit operator Model(WeaponHash h) => new Model(h);
        public static implicit operator Model(VehicleHash h) => new Model(h);
        public static implicit operator GTA.Native.InputArgument(Model m) => new GTA.Native.InputArgument(m.Hash);
        public override int GetHashCode() => Hash;
        public override string ToString() => "0x" + Hash.ToString("X");
    }
}

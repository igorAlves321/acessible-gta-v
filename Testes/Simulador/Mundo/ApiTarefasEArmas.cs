using System;
using System.Linq;
using GTA;
using GTA.Math;

namespace Simulador
{
    public static partial class Api
    {
        private static Coisa Dono(object taskInvoker) => (Coisa)((TaskInvoker)taskInvoker).__Bag["__coisa"];

        /// <summary>Quem pediu cada tarefa: o relato mostra o que o piloto do mod mandou o personagem fazer.</summary>
        private static void Mandar(Coisa c, Tarefa t)
        {
            bool igual = c.Tarefa != null && c.Tarefa.Nome == t.Nome;
            c.Tarefa = t;
            if (c == M.Eu && !igual) M.Contar("o mod mandou o personagem: " + t.Nome);
        }

        private static void LigarTarefas()
        {
            G("TaskInvoker.ClearAll", (s, a) => { Dono(s).Tarefa = null; return null; });
            G("TaskInvoker.ClearAllImmediately", (s, a) => { Dono(s).Tarefa = null; return null; });
            G("TaskInvoker.GoTo", (s, a) =>
            {
                Vector3 alvo = a[0] is Vector3 v ? v : C(a[0]).Onde;
                Mandar(Dono(s), new IrAPe { Alvo = alvo, Velocidade = 1.5f, Nome = "andar até " + Ponto(alvo) });
                return null;
            });
            G("TaskInvoker.RunTo", (s, a) => { Mandar(Dono(s), new IrAPe { Alvo = (Vector3)a[0], Velocidade = 5f, Nome = "correr até " + Ponto((Vector3)a[0]) }); return null; });
            G("TaskInvoker.GoStraightTo", (s, a) => { Mandar(Dono(s), new IrAPe { Alvo = (Vector3)a[0], Velocidade = 1.5f, Nome = "andar reto até " + Ponto((Vector3)a[0]) }); return null; });
            G("TaskInvoker.FollowPointRoute", (s, a) =>
            {
                Vector3[] pontos = a.OfType<Vector3[]>().FirstOrDefault() ?? Array.Empty<Vector3>();
                Mandar(Dono(s), new Rota { Pontos = pontos.ToList(), Velocidade = 1.5f, Nome = "rota a pé" });
                return null;
            });
            G("TaskInvoker.DriveTo", (s, a) =>
            {
                Mandar(Dono(s), new Dirigir { Alvo = (Vector3)a[1], Velocidade = Convert.ToSingle(a[3]), Chegada = Math.Max(3f, Convert.ToSingle(a[2])), Nome = "dirigir até " + Ponto((Vector3)a[1]) });
                return null;
            });
            G("TaskInvoker.CruiseWithVehicle", (s, a) => { Mandar(Dono(s), new Dirigir { Alvo = null, Velocidade = Convert.ToSingle(a[1]), Nome = "dirigir à toa" }); return null; });
            G("TaskInvoker.WanderAround", (s, a) => null);
            G("TaskInvoker.StartVehicleMission", (s, a) =>
            {
                float vel = Convert.ToSingle(a[3]);
                var tipo = (VehicleMissionType)a[2];
                if (a[1] is Vector3 ponto)
                    Mandar(Dono(s), new Dirigir { Alvo = ponto, Velocidade = vel, Chegada = Math.Max(3f, Convert.ToSingle(a[5])), Nome = $"missão de veículo {tipo} até {Ponto(ponto)}" });
                else
                    Mandar(Dono(s), new Perseguir { Alvo = C(a[1]), Velocidade = vel, Distancia = Math.Max(4f, Convert.ToSingle(a[5])), Nome = $"missão de veículo {tipo} atrás de {C(a[1])}" });
                return null;
            });
            G("TaskInvoker.VehicleChase", (s, a) => { Mandar(Dono(s), new Perseguir { Alvo = C(a[0]), Velocidade = 40f, Nome = "perseguir " + C(a[0]) }); return null; });
            G("TaskInvoker.ChaseWithGroundVehicle", (s, a) => { Mandar(Dono(s), new Perseguir { Alvo = C(a[0]), Velocidade = 40f, Nome = "perseguir " + C(a[0]) }); return null; });
            G("TaskInvoker.EnterVehicle", (s, a) =>
            {
                Coisa v = C(a[0]);
                int assento = a.Length > 1 ? (int)(VehicleSeat)a[1] : -1;
                Mandar(Dono(s), new EntrarNoVeiculo { Veiculo = v, Assento = assento < -1 ? -1 : assento, Nome = "entrar em " + v });
                return null;
            });
            G("TaskInvoker.WarpIntoVehicle", (s, a) => { M.Entrar(Dono(s), C(a[0]), (int)(VehicleSeat)a[1]); return null; });
            G("TaskInvoker.LeaveVehicle", (s, a) => { M.Sair(Dono(s)); return null; });
            G("TaskInvoker.WarpOutOfVehicle", (s, a) => { M.Sair(Dono(s)); return null; });
            G("TaskInvoker.ParkVehicle", (s, a) => { Mandar(Dono(s), new Dirigir { Alvo = (Vector3)a[1], Velocidade = 5f, Chegada = 1.5f, Nome = "estacionar" }); return null; });
            G("TaskInvoker.FollowToOffsetFromEntity", (s, a) =>
            {
                Coisa alvo = C(a[0]);
                Mandar(Dono(s), new IrAPe { Alvo = alvo.Onde, Velocidade = Convert.ToSingle(a[2]) * 1.5f, Chegada = 2f, Nome = "seguir a pé " + alvo });
                return null;
            });
            G("TaskInvoker.StandStill", (s, a) => { Dono(s).Tarefa = null; return null; });
            G("TaskInvoker.AchieveHeading", (s, a) => { Dono(s).Rumo = Mundo.Normal(Convert.ToSingle(a[0])); return null; });
            G("TaskInvoker.TurnTo", (s, a) =>
            {
                Vector3 alvo = a[0] is Vector3 v ? v : C(a[0]).Onde;
                Dono(s).Rumo = (alvo - Dono(s).Onde).ToHeading();
                return null;
            });
            G("TaskInvoker.FightAgainst", (s, a) => { Dono(s).Tarefa = new Atacar { Alvo = C(a[0]), Nome = "atacar" }; return null; });
            G("TaskInvoker.FightAgainstHatedTargets", (s, a) => null);
            G("TaskInvoker.ShootAt", (s, a) => null);
            G("TaskInvoker.AimAt", (s, a) => null);
            G("TaskInvoker.LookAt", (s, a) => null);
            G("TaskInvoker.ClearLookAt", (s, a) => null);
            G("TaskInvoker.Wait", (s, a) => null);
        }

        private static string Ponto(Vector3 p) => $"({p.X:0}, {p.Y:0})";

        // ---------- Armas ----------

        private static WeaponCollection ArmasDe(Coisa c)
        {
            if (!c.Objeto.__Bag.TryGetValue("__armas", out object a))
            {
                var w = new WeaponCollection(__Marca.Valor);
                w.__Bag["__coisa"] = c;
                c.Objeto.__Bag["__armas"] = a = w;
            }
            return (WeaponCollection)a;
        }

        private static Weapon Arma(Coisa c, uint hash)
        {
            var w = new Weapon(__Marca.Valor);
            w.__Bag["__coisa"] = c;
            w.__Bag["__hash"] = hash;
            return w;
        }

        private static Coisa DonoDaArma(object o) => (Coisa)((__IStub)o).__Bag["__coisa"];

        private static void LigarArmas()
        {
            G("WeaponCollection.Current", (s, a) => Arma(DonoDaArma(s), DonoDaArma(s).Arma));
            G("WeaponCollection.Item", (s, a) => Arma(DonoDaArma(s), Convert.ToUInt32(a[0])));
            G("WeaponCollection.HasWeapon", (s, a) => DonoDaArma(s).Arma == Convert.ToUInt32(a[0]));
            G("WeaponCollection.Give", (s, a) =>
            {
                Coisa c = DonoDaArma(s);
                c.Arma = Convert.ToUInt32(a[0]);
                c.Municao = Convert.ToInt32(a[1]);
                return Arma(c, c.Arma);
            });
            G("WeaponCollection.Select", (s, a) => { DonoDaArma(s).Arma = Convert.ToUInt32(a[0] is Weapon w ? w.__Bag["__hash"] : a[0]); return true; });
            G("WeaponCollection.BestWeapon", (s, a) => Arma(DonoDaArma(s), DonoDaArma(s).Arma));
            G("Weapon.Hash", (s, a) => (WeaponHash)(uint)((Weapon)s).__Bag["__hash"]);
            G("Weapon.IsPresent", (s, a) => (uint)((Weapon)s).__Bag["__hash"] != (uint)WeaponHash.Unarmed);
            G("Weapon.Ammo", (s, a) => DonoDaArma(s).Municao);
            G("Weapon.AmmoInClip", (s, a) => Math.Min(12, DonoDaArma(s).Municao));
            G("Weapon.MaxAmmoInClip", (s, a) => 12);
            G("Weapon.DefaultClipSize", (s, a) => 12);
            G("Weapon.MaxAmmo", (s, a) => 250);
            G("Weapon.Group", (s, a) => (uint)((Weapon)s).__Bag["__hash"] == (uint)WeaponHash.Unarmed ? WeaponGroup.Unarmed : WeaponGroup.Pistol);
            G("Weapon.LocalizedName", (s, a) => NomeDaArma((uint)((Weapon)s).__Bag["__hash"]));
            G("Weapon.DisplayName", (s, a) => NomeDaArma((uint)((Weapon)s).__Bag["__hash"]));
            G("Weapon.GetDisplayNameFromHash", (s, a) => NomeDaArma(Convert.ToUInt32(a[0])));
        }

        private static string NomeDaArma(uint hash) =>
            hash == (uint)WeaponHash.Pistol ? "Pistola"
            : hash == (uint)WeaponHash.CarbineRifle ? "Carabina"
            : hash == (uint)WeaponHash.Unarmed ? "Desarmado"
            : "Arma";
    }
}

namespace Simulador
{
    public static partial class Api
    {
        /// <summary>Os globais dos scripts: cada GlobalVariable guarda o índice; o valor vem do mundo falso.</summary>
        public static void LigarGlobais()
        {
            G("GlobalVariable.Get", (s, a) => Global((int)a[0]));
            G("GlobalVariable.GetStructField", (s, a) => Global(Indice(s) + (int)a[0]));
            G("GlobalVariable.GetArrayItem", (s, a) => Global(Indice(s) + 1 + (int)a[0] * (int)a[1]));
            G("GlobalVariable.Read", (s, a) => M.Globais.TryGetValue(Indice(s), out object v) ? v : null);
            G("GlobalVariable.Write", (s, a) => { M.Globais[Indice(s)] = a[0]; return null; });
        }

        private static GTA.Native.GlobalVariable Global(int i)
        {
            var g = new GTA.Native.GlobalVariable(__Marca.Valor);
            g.__Bag["__i"] = i;
            return g;
        }

        private static int Indice(object s) => (int)((__IStub)s).__Bag["__i"];
    }
}

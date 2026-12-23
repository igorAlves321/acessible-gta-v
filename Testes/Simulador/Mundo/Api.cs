using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace Simulador
{
    /// <summary>Liga a API falsa do Script Hook V .NET ao mundo falso: um manipulador por membro.</summary>
    public static partial class Api
    {
        private static Mundo M => Mundo.Atual;

        private static void G(string nome, Func<object, object[], object> f) => __Stub.Manipuladores[nome] = (s, a) => f(s, a);

        private static void S(string nome, Action<object, object[]> f) =>
            __Stub.Manipuladores["set:" + nome] = (s, a) => { f(s, a); return null; };

        private static Coisa C(object o) => M.De(o) ?? throw new InvalidOperationException("Objeto sem coisa no mundo falso: " + o);

        private static Coisa Cn(object o) => o == null ? null : M.De(o);

        private static Ped P(Coisa c) => (Ped)c?.Objeto;
        private static Vehicle V(Coisa c) => (Vehicle)c?.Objeto;

        public static void Ligar()
        {
            __Stub.ConverterExtra = Converter;
            LigarJogo();
            LigarEntidades();
            LigarPessoas();
            LigarVeiculos();
            LigarMarcadores();
            LigarMundo();
            LigarTarefas();
            LigarArmas();
            LigarCamera();
            LigarModelos();
            LigarGlobais();
            LigarSondas();
            Nativas.Ligar();
        }

        /// <summary>Número de handle pra Ped/Vehicle/Entity, como faz o Function.Call&lt;Ped&gt;.</summary>
        private static object Converter(object v, Type t)
        {
            if (typeof(PoolObject).IsAssignableFrom(t) && v is int handle)
            {
                if (handle == 0) return null;
                Coisa c = M.PeloHandle(handle);
                return c != null && t.IsInstanceOfType(c.Objeto) ? c.Objeto : null;
            }
            if (t == typeof(int) && v is Entity e && M.De(e) is Coisa ce) return ce.Handle;
            return null;
        }

        // ---------- Game, Player, tela ----------

        private static void LigarJogo()
        {
            G("Game.Player", (s, a) => M.Jogador);
            G("Game.GameTime", (s, a) => Tempo.Agora);
            G("Game.IsLoading", (s, a) => false);
            G("Game.IsPaused", (s, a) => false);
            G("Game.IsMissionActive", (s, a) => M.MissaoAtiva);
            G("Game.IsCutsceneActive", (s, a) => M.Cena);
            G("Game.Language", (s, a) => Language.Portuguese);
            G("Game.LastFrameTime", (s, a) => Tempo.Frame / 1000f);
            G("Game.FPS", (s, a) => 30f);
            G("Game.TimeScale", (s, a) => M.EscalaDoTempo);
            S("Game.TimeScale", (s, a) => M.EscalaDoTempo = (float)a[a.Length - 1]);
            G("Game.IsWaypointActive", (s, a) => M.Waypoint != null);
            G("Game.MaxWantedLevel", (s, a) => 5);
            G("Game.GenerateHash", (s, a) => Model.Joaat((string)a[0]));
            G("Game.GetLocalizedString", (s, a) => a[0] is string k && M.Rotulos.TryGetValue(k, out string t) ? t : "");
            G("Game.IsControlPressed", (s, a) => M.Apertado((Control)a[a.Length - 1]));
            G("Game.IsControlJustPressed", (s, a) => M.AcabouDeApertar((Control)a[a.Length - 1]));
            // Nenhuma missão simulada desliga o botão de correr.
            G("Game.IsControlEnabled", (s, a) => true);
            G("Game.IsEnabledControlPressed", (s, a) => M.Apertado((Control)a[a.Length - 1]));
            G("Game.IsDisabledControlPressed", (s, a) => M.Apertado((Control)a[a.Length - 1]));
            G("Game.GetControlValueNormalized", (s, a) => M.Valor((Control)a[a.Length - 1]));
            G("Game.GetDisabledControlValueNormalized", (s, a) => M.Valor((Control)a[a.Length - 1]));
            G("Game.SetControlValueNormalized", (s, a) => { M.ValoresDoMod[(Control)a[0]] = Convert.ToSingle(a[1]); return null; });
            G("Game.DisableControlThisFrame", (s, a) => { M.Desligados.Add((Control)a[a.Length - 1]); return null; });
            G("Game.EnableControlThisFrame", (s, a) => null);
            G("Game.IsKeyPressed", (s, a) => false);
            G("Game.GetProfileSetting", (s, a) => 0);

            G("Player.Character", (s, a) => P(M.Eu));
            G("Player.Handle", (s, a) => 0);
            G("Player.CanControlCharacter", (s, a) => !M.Cena && !M.JogoNoControle);
            G("Player.IsDead", (s, a) => M.Eu.Morta);
            G("Player.IsAlive", (s, a) => !M.Eu.Morta);
            G("Player.IsPlaying", (s, a) => true);
            G("Player.WantedLevel", (s, a) => M.Procurado);
            S("Player.WantedLevel", (s, a) => M.Procurado = Convert.ToInt32(a[0]));
            G("Player.IsAiming", (s, a) => M.Apertado(Control.Aim) && M.Eu.Arma != (uint)WeaponHash.Unarmed);
            G("Player.IsTargetingAnything", (s, a) => M.Apertado(Control.Aim) && M.NaMira(4f) != null);
            G("Player.TargetedEntity", (s, a) => M.Apertado(Control.Aim) ? P(M.NaMira(4f)) : null);
            G("Player.LockedOnEntity", (s, a) => null);
            G("Player.IsInvincible", (s, a) => M.Invencivel);
            S("Player.IsInvincible", (s, a) => M.Invencivel = (bool)a[0]);
            G("Player.LastVehicle", (s, a) => V(M.Eu.Veiculo ?? (M.UltimoVeiculo != null && M.UltimoVeiculo.Existe ? M.UltimoVeiculo : null)));
            G("Player.Money", (s, a) => 0);
            G("Player.MaxArmor", (s, a) => 100);
            G("Player.RemainingSprintStamina", (s, a) => 100f);
            G("Player.RemainingUnderwaterTime", (s, a) => 10f);

            G("Screen.SubtitleMessage", (s, a) => M.Legenda ?? "");
            G("Screen.HelpTextMessage", (s, a) => M.Ajuda ?? "");
            G("Screen.IsHelpTextDisplayed", (s, a) => M.AjudaNaTela);
            G("Screen.IsEffectActive", (s, a) => false);

            G("Script.Wait", (s, a) => null);
        }

        // ---------- Entidades ----------

        private static readonly string[] TiposDeEntidade = { "PoolObject", "Entity", "Ped", "Vehicle", "Prop" };

        private static void LigarEntidades()
        {
            foreach (string t in TiposDeEntidade)
            {
                G(t + ".Exists", (s, a) => Cn(s) is Coisa c && c.Existe);
                G(t + ".Delete", (s, a) => { if (Cn(s) is Coisa c && c != M.Eu) M.Apagar(c); return null; });
                G(t + ".MarkAsNoLongerNeeded", (s, a) => null);
            }

            G("PoolObject.Handle", (s, a) => Cn(s)?.Handle ?? 0);
            G("Entity.FromHandle", (s, a) => M.PeloHandle((int)a[0])?.Objeto);
            G("Entity.Position", (s, a) => C(s).Onde);
            S("Entity.Position", (s, a) => { Coisa c = C(s); if (c.Veiculo != null) M.Sair(c); c.Posicao = (Vector3)a[0]; });
            G("Entity.PositionNoOffset", (s, a) => C(s).Onde);
            G("Entity.AbovePosition", (s, a) => C(s).Onde + new Vector3(0, 0, 1f));
            G("Entity.Heading", (s, a) => C(s).Veiculo?.Rumo ?? C(s).Rumo);
            S("Entity.Heading", (s, a) => C(s).Rumo = Mundo.Normal(Convert.ToSingle(a[0])));
            G("Entity.Rotation", (s, a) => new Vector3(0, 0, C(s).Veiculo?.Rumo ?? C(s).Rumo));
            G("Entity.ForwardVector", (s, a) => (C(s).Veiculo ?? C(s)).Frente);
            G("Entity.RightVector", (s, a) => (C(s).Veiculo ?? C(s)).Direita);
            G("Entity.UpVector", (s, a) => Vector3.WorldUp);
            G("Entity.Velocity", (s, a) => (C(s).Veiculo ?? C(s)).Velocidade);
            S("Entity.Velocity", (s, a) => C(s).Velocidade = (Vector3)a[0]);
            G("Entity.Speed", (s, a) => (C(s).Veiculo ?? C(s)).Velocidade.Length());
            G("Entity.Model", (s, a) => C(s).Modelo);
            G("Entity.Health", (s, a) => C(s).Vida);
            S("Entity.Health", (s, a) => C(s).Vida = Convert.ToInt32(a[0]));
            G("Entity.HealthFloat", (s, a) => (float)C(s).Vida);
            G("Entity.MaxHealth", (s, a) => C(s).VidaMaxima);
            G("Entity.MaxHealthFloat", (s, a) => (float)C(s).VidaMaxima);
            G("Entity.IsDead", (s, a) => C(s).Morta);
            G("Entity.IsAlive", (s, a) => !C(s).Morta);
            G("Entity.IsVisible", (s, a) => C(s).Visivel);
            G("Entity.IsOnScreen", (s, a) => C(s).Visivel);
            G("Entity.HeightAboveGround", (s, a) => C(s).Tipo == TipoDeCoisa.Veiculo ? 0.5f : 1f);
            G("Entity.IsInWater", (s, a) => false);
            G("Entity.IsInAir", (s, a) => false);
            G("Entity.IsOnFire", (s, a) => false);
            G("Entity.IsUpsideDown", (s, a) => false);
            G("Entity.IsPersistent", (s, a) => C(s).DaMissao);
            S("Entity.IsPersistent", (s, a) => { });
            G("Entity.IsInvincible", (s, a) => false);
            G("Entity.EntityType", (s, a) => C(s).Tipo == TipoDeCoisa.Pessoa ? EntityType.Ped : C(s).Tipo == TipoDeCoisa.Veiculo ? EntityType.Vehicle : EntityType.Prop);
            G("Entity.PopulationType", (s, a) => C(s).DaMissao ? EntityPopulationType.Mission : EntityPopulationType.RandomAmbient);
            G("Entity.AttachedBlip", (s, a) => M.Marcadores.FirstOrDefault(b => M.DonoDe(b) == C(s)));
            G("Entity.AttachedBlips", (s, a) => M.Marcadores.Where(b => M.DonoDe(b) == C(s)).ToArray());
            G("Entity.IsAttached", (s, a) => false);
            G("Entity.IsInRange", (s, a) => C(s).Onde.DistanceTo((Vector3)a[0]) <= Convert.ToSingle(a[1]));
            G("Entity.IsNearEntity", (s, a) => C(s).Onde.DistanceTo(C(a[0]).Onde) <= ((Vector3)a[1]).Length());
            G("Entity.GetOffsetPosition", (s, a) => Deslocar(C(s), (Vector3)a[0]));
            G("Entity.GetPositionOffset", (s, a) => Relativo(C(s), (Vector3)a[0]));
            G("Entity.HasCollided", (s, a) => false);
            G("Entity.IsOccluded", (s, a) => false);
            G("Entity.IsStopped", (s, a) => (C(s).Veiculo ?? C(s)).Velocidade.Length() < 0.2f);
            G("Entity.Opacity", (s, a) => 255);

            // Ossos: a cabeça e o peito acima da posição.
            G("PedBoneCollection.Item", (s, a) => Osso(s, a.Length > 0 ? a[0] : null));
            G("EntityBoneCollection.Item", (s, a) => Osso(s, a.Length > 0 ? a[0] : null));
            G("PedBoneCollection.Core", (s, a) => Osso(s, Bone.SkelRoot));
            G("EntityBone.Position", (s, a) => PosicaoDoOsso((EntityBone)s));
            G("EntityBone.IsValid", (s, a) => true);
            G("EntityBone.Index", (s, a) => 1);
            G("EntityBone.Owner", (s, a) => ((EntityBone)s).__Bag["__dono"]);
        }

        private static object Osso(object colecao, object qual)
        {
            var dono = ((__IStub)colecao).__Bag.TryGetValue("__dono", out object d) ? d : null;
            var osso = new PedBone(__Marca.Valor);
            osso.__Bag["__dono"] = dono;
            osso.__Bag["__osso"] = qual;
            return osso;
        }

        private static Vector3 PosicaoDoOsso(EntityBone osso)
        {
            Coisa c = M.De(osso.__Bag["__dono"]);
            float altura = osso.__Bag["__osso"] is Bone b && (b == Bone.SkelHead || b == Bone.IKHead) ? 0.65f : 0.35f;
            return c.Onde + new Vector3(0, 0, altura);
        }

        private static Vector3 Deslocar(Coisa c, Vector3 rel)
        {
            Coisa b = c.Veiculo ?? c;
            return b.Posicao + b.Direita * rel.X + b.Frente * rel.Y + new Vector3(0, 0, rel.Z);
        }

        private static Vector3 Relativo(Coisa c, Vector3 mundo)
        {
            Coisa b = c.Veiculo ?? c;
            Vector3 d = mundo - b.Posicao;
            return new Vector3(Vector3.Dot(d, b.Direita), Vector3.Dot(d, b.Frente), d.Z);
        }

        // ---------- Pessoas ----------

        private static void LigarPessoas()
        {
            G("Ped.IsInVehicle", (s, a) => a.Length == 0 || a[0] == null ? C(s).Veiculo != null : C(s).Veiculo == Cn(a[0]));
            G("Ped.IsSittingInVehicle", (s, a) => a.Length == 0 || a[0] == null ? C(s).Veiculo != null : C(s).Veiculo == Cn(a[0]));
            G("Ped.IsOnFoot", (s, a) => C(s).Veiculo == null);
            G("Ped.CurrentVehicle", (s, a) => V(C(s).Veiculo));
            G("Ped.VehicleTryingToEnter", (s, a) => null);
            G("Ped.LastVehicle", (s, a) => V(C(s).Veiculo));
            G("Ped.SeatIndex", (s, a) => (VehicleSeat)C(s).Assento);
            G("Ped.IsHuman", (s, a) => Modelos.TipoDe(C(s).Modelo) == Modelos.Tipo.Humano);
            G("Ped.Gender", (s, a) => Modelos.Mulher(C(s).Modelo) ? Gender.Female : Gender.Male);
            G("Ped.IsPlayer", (s, a) => C(s) == M.Eu);
            G("Ped.Armor", (s, a) => C(s).Colete);
            S("Ped.Armor", (s, a) => C(s).Colete = Convert.ToInt32(a[0]));
            G("Ped.ArmorFloat", (s, a) => (float)C(s).Colete);
            G("Ped.IsInjured", (s, a) => C(s).Morta);
            G("Ped.IsShooting", (s, a) => C(s) == M.Eu ? M.Apertado(Control.Attack) : C(s).Atirando && !C(s).Morta);
            G("Ped.IsAiming", (s, a) => C(s) == M.Eu ? M.Apertado(Control.Aim) : C(s).Atirando && !C(s).Morta);
            G("Ped.IsInCombat", (s, a) => C(s).Lado == Lado.Inimigo && !C(s).Morta);
            G("Ped.IsInCombatAgainst", (s, a) => C(s).Lado == Lado.Inimigo && !C(s).Morta && Cn(a[0]) == M.Eu);
            G("Ped.IsFleeing", (s, a) => false);
            G("Ped.IsWalking", (s, a) => C(s).Velocidade2D > 0.5f && C(s).Velocidade2D < 2.5f && C(s).Veiculo == null);
            G("Ped.IsRunning", (s, a) => C(s).Velocidade2D >= 2.5f && C(s).Veiculo == null);
            G("Ped.IsStopped", (s, a) => (C(s).Veiculo ?? C(s)).Velocidade2D < 0.2f);
            G("Ped.IsGettingIntoVehicle", (s, a) => C(s).Tarefa is EntrarNoVeiculo);
            G("Ped.IsInCover", (s, a) => C(s) == M.Eu && M.EmCobertura);
            G("Ped.IsGoingIntoCover", (s, a) => false);
            G("Ped.IsReloading", (s, a) => false);
            G("Ped.IsDucking", (s, a) => false);
            G("Ped.IsInGroup", (s, a) => C(s).Lado == Lado.Amigo);
            G("Ped.RelationshipGroup", (s, a) => new RelationshipGroup(Model.Joaat(C(s).Lado.ToString())));
            G("Ped.GetRelationshipWithPed", (s, a) => Relacao(C(s), C(a[0])));
            G("Ped.Task", (s, a) => Tarefas(C(s)));
            G("Ped.TaskSequenceProgress", (s, a) => -1);
            G("Ped.Weapons", (s, a) => ArmasDe(C(s)));
            G("Ped.Bones", (s, a) => { var b = new PedBoneCollection(__Marca.Valor); b.__Bag["__dono"] = s; return b; });
            G("Ped.Accuracy", (s, a) => C(s).Pontaria);
            S("Ped.Accuracy", (s, a) => C(s).Pontaria = Convert.ToInt32(a[0]));
            G("Ped.Money", (s, a) => 0);
            G("Ped.CanBeTargetted", (s, a) => true);
            G("Ped.IsInPoliceVehicle", (s, a) => false);
            G("Ped.IsInBoat", (s, a) => false);
            G("Ped.IsInHeli", (s, a) => false);
            G("Ped.IsInPlane", (s, a) => false);
            G("Ped.IsInFlyingVehicle", (s, a) => false);
            G("Ped.IsOnBike", (s, a) => C(s).Veiculo != null && Modelos.TipoDe(C(s).Veiculo.Modelo) == Modelos.Tipo.Moto);
            G("Ped.Kill", (s, a) => { C(s).Vida = 0; return null; });
            G("Ped.GetVehicleIsTryingToEnter", (s, a) => null);
            G("Ped.IsTryingToEnterALockedVehicle", (s, a) => false);
            G("Ped.CanRagdoll", (s, a) => true);
        }

        private static Relationship Relacao(Coisa de, Coisa com)
        {
            if (com != M.Eu) return Relationship.Neutral;
            switch (de.Lado)
            {
                case Lado.Inimigo: return Relationship.Hate;
                case Lado.Amigo: return Relationship.Companion;
                case Lado.Policia: return M.Procurado > 0 ? Relationship.Hate : Relationship.Neutral;
                default: return Relationship.Neutral;
            }
        }

        private static TaskInvoker Tarefas(Coisa c)
        {
            if (!c.Objeto.__Bag.TryGetValue("__tarefas", out object t))
            {
                var ti = new TaskInvoker(__Marca.Valor);
                ti.__Bag["__coisa"] = c;
                c.Objeto.__Bag["__tarefas"] = t = ti;
            }
            return (TaskInvoker)t;
        }

        // ---------- Veículos ----------

        private static void LigarVeiculos()
        {
            G("Vehicle.Driver", (s, a) => P(C(s).Motorista));
            G("Vehicle.GetPedOnSeat", (s, a) => P(C(s).Ocupantes.FirstOrDefault(o => o.Assento == (int)(VehicleSeat)a[0])));
            G("Vehicle.IsSeatFree", (s, a) => C(s).Ocupantes.All(o => o.Assento != (int)(VehicleSeat)a[0]));
            G("Vehicle.Occupants", (s, a) => C(s).Ocupantes.Select(P).ToArray());
            G("Vehicle.Passengers", (s, a) => C(s).Ocupantes.Where(o => o.Assento != -1).Select(P).ToArray());
            G("Vehicle.PassengerCount", (s, a) => C(s).Ocupantes.Count(o => o.Assento != -1));
            G("Vehicle.PassengerCapacity", (s, a) => 3);
            G("Vehicle.IsEngineRunning", (s, a) => C(s).MotorLigado);
            G("Vehicle.EngineHealth", (s, a) => C(s).VidaDoMotor);
            G("Vehicle.BodyHealth", (s, a) => C(s).VidaDaLataria);
            G("Vehicle.PetrolTankHealth", (s, a) => C(s).VidaDoTanque);
            G("Vehicle.IsDriveable", (s, a) => !C(s).Morta);
            G("Vehicle.IsAircraft", (s, a) => Modelos.TipoDe(C(s).Modelo) is Modelos.Tipo.Aviao or Modelos.Tipo.Helicoptero);
            G("Vehicle.IsBoat", (s, a) => false);
            G("Vehicle.IsOnAllWheels", (s, a) => true);
            G("Vehicle.IsStopped", (s, a) => C(s).Velocidade2D < 0.2f);
            G("Vehicle.IsInBurnout", (s, a) => false);
            G("Vehicle.LocalizedName", (s, a) => Modelos.NomeDe(C(s).Modelo) ?? "");
            G("Vehicle.DisplayName", (s, a) => Modelos.NomeDe(C(s).Modelo) ?? "");
            G("Vehicle.ClassLocalizedName", (s, a) => "Carro");
            G("Vehicle.ClassType", (s, a) => VehicleClass.Sports);
            G("Vehicle.Type", (s, a) => Modelos.TipoDe(C(s).Modelo) == Modelos.Tipo.Moto ? VehicleType.Motorcycle : VehicleType.Automobile);
            G("Vehicle.GetModelDisplayName", (s, a) => "SIM_VEH_" + ((Model)a[0]).Hash);
            G("Vehicle.GetModelClass", (s, a) => VehicleClass.Sports);
            G("Vehicle.WheelSpeed", (s, a) => C(s).Velocidade2D);
            G("Vehicle.CurrentGear", (s, a) => 1);
            G("Vehicle.CurrentRPM", (s, a) => 0.5f);
            G("Vehicle.Throttle", (s, a) => M.Valor(Control.VehicleAccelerate));
            G("Vehicle.SteeringAngle", (s, a) => 0f);
            G("Vehicle.LockStatus", (s, a) => VehicleLockStatus.Unlocked);
            G("Vehicle.IsSirenActive", (s, a) => false);
            G("Vehicle.HasSiren", (s, a) => false);
            G("Vehicle.IsDamaged", (s, a) => C(s).VidaDaLataria < 1000);
            G("Vehicle.Repair", (s, a) => null);
        }

        // ---------- Marcadores ----------

        private static void LigarMarcadores()
        {
            G("Blip.Exists", (s, a) => ((Blip)s).__Bag.TryGetValue("__existe", out object e) && (bool)e);
            G("Blip.Position", (s, a) => M.PosicaoDe((Blip)s));
            G("Blip.Entity", (s, a) => M.DonoDe((Blip)s)?.Objeto);
            G("Blip.GetAppropriateName", (s, a) => ((Blip)s).__Bag["__nome"] as string ?? "");
            G("Blip.Name", (s, a) => ((Blip)s).__Bag["__nome"] as string ?? "");
            G("Blip.DisplayType", (s, a) => BlipDisplayType.Default);
            G("Blip.IsOnMinimap", (s, a) => true);
            G("Blip.IsShortRange", (s, a) => false);
            G("Blip.IsFriendly", (s, a) => false);
            G("Blip.Delete", (s, a) => { M.RemoverMarcador((Blip)s); return null; });
            
        }

        // ---------- Mundo ----------

        private static void LigarMundo()
        {
            G("World.GetAllBlips", (s, a) =>
            {
                var icones = a.Length > 0 && a[0] is BlipSprite[] l && l.Length > 0 ? l : null;
                return M.Marcadores.Where(b => icones == null || icones.Contains((BlipSprite)b.__Bag["Sprite"])).ToArray();
            });
            G("World.GetNearbyBlips", (s, a) => M.Marcadores.Where(b => M.PosicaoDe(b).DistanceTo((Vector3)a[0]) <= Convert.ToSingle(a[1])).ToArray());
            G("World.GetNearbyPeds", (s, a) => Perto(M.Pessoas, a).Select(P).ToArray());
            G("World.GetNearbyVehicles", (s, a) => Perto(M.Veiculos, a).Select(V).ToArray());
            G("World.GetNearbyProps", (s, a) => Perto(M.Coisas.Values.Where(c => c.Tipo == TipoDeCoisa.Objeto && c.Existe), a).Select(c => (Prop)c.Objeto).ToArray());
            G("World.GetNearbyEntities", (s, a) => Perto(M.Coisas.Values.Where(c => c.Existe), a).Select(c => c.Objeto).ToArray());
            G("World.GetNearbyPickupObjects", (s, a) => Array.Empty<Prop>());
            G("World.GetAllPeds", (s, a) => M.Pessoas.Select(P).ToArray());
            G("World.GetAllVehicles", (s, a) => M.Veiculos.Select(V).ToArray());
            G("World.GetClosestPed", (s, a) => P(Perto(M.Pessoas, a).FirstOrDefault()));
            G("World.GetClosestVehicle", (s, a) => V(Perto(M.Veiculos, a).FirstOrDefault()));
            G("World.WaypointPosition", (s, a) => M.Waypoint ?? Vector3.Zero);
            S("World.WaypointPosition", (s, a) => M.Waypoint = (Vector3)a[0]);
            G("World.RemoveWaypoint", (s, a) => { M.Waypoint = null; return null; });
            G("World.GetGroundHeight", (s, a) => ChaoEm(a[0] is Vector3 v ? v : new Vector3(((Vector2)a[0]).X, ((Vector2)a[0]).Y, 0)));
            G("World.GetSafeCoordForPed", (s, a) => a[0]);
            G("World.GetNextPositionOnStreet", (s, a) => a[0] is Vector3 v ? v : (Vector3)(Vector2)a[0]);
            G("World.GetNextPositionOnSidewalk", (s, a) => a[0] is Vector3 v ? v : (Vector3)(Vector2)a[0]);
            G("World.CalculateTravelDistance", (s, a) => ((Vector3)a[0]).DistanceTo((Vector3)a[1]));
            G("World.GetDistance", (s, a) => ((Vector3)a[0]).DistanceTo((Vector3)a[1]));
            G("World.CurrentDate", (s, a) => new DateTime(2013, 9, 17, 10, 0, 0).AddMilliseconds(Tempo.Agora * 30));
            G("World.CurrentTimeOfDay", (s, a) => TimeSpan.FromHours(10).Add(TimeSpan.FromMilliseconds(Tempo.Agora * 30)));
            G("World.Weather", (s, a) => Weather.Clear);
            G("World.NextWeather", (s, a) => Weather.Clear);
            G("World.GetStreetName", (s, a) => M.RegiaoEm(a[0] is Vector3 v ? v : (Vector3)(Vector2)a[0])?.Rua ?? "");
            G("World.GetZoneLocalizedName", (s, a) => M.RegiaoEm(a[0] is Vector3 v ? v : (Vector3)(Vector2)a[0])?.Bairro ?? "");
            G("World.GetZoneDisplayName", (s, a) => M.RegiaoEm(a[0] is Vector3 v ? v : (Vector3)(Vector2)a[0])?.CodigoDoBairro ?? "");
            
            
            G("World.RaycastCapsule", (s, a) => new RaycastResult(__Marca.Valor));
            
            
            
            
            G("ShapeTest.StartTestBox", (s, a) => new ShapeTestHandle(__Marca.Valor));
            G("ShapeTestHandle.IsRequestFailed", (s, a) => false);
            
            G("World.AddRelationshipGroup", (s, a) => new RelationshipGroup(Model.Joaat((string)a[0])));
        }

                public static float ChaoEm(Vector3 p) => M.AlturaDoChao(p);

        /// <summary>Os de perto, do mais perto pro mais longe. Aceita (posição, raio) ou (ped, raio).</summary>
        private static IEnumerable<Coisa> Perto(IEnumerable<Coisa> coisas, object[] a)
        {
            Vector3 centro;
            Coisa ignorar = null;
            if (a[0] is Ped ped) { ignorar = C(ped); centro = ignorar.Onde; }
            else centro = (Vector3)a[0];
            float raio = a.Length > 1 && a[1] is float r ? r : 50f;
            return coisas.Where(c => c != ignorar && c.Onde.DistanceTo(centro) <= raio).OrderBy(c => c.Onde.DistanceTo(centro));
        }

        // ---------- Câmera ----------

        private static void LigarCamera()
        {
            G("GameplayCamera.Direction", (s, a) => M.DirecaoDaCamera);
            G("GameplayCamera.ForwardVector", (s, a) => M.DirecaoDaCamera);
            G("GameplayCamera.Position", (s, a) => M.Eu.Onde - M.DirecaoDaCamera * 3f + new Vector3(0, 0, 0.6f));
            G("GameplayCamera.Rotation", (s, a) => new Vector3(M.CameraInclinacao, 0, M.RumoDaCamera));
            G("GameplayCamera.RelativeHeading", (s, a) => M.CameraRelativa);
            S("GameplayCamera.RelativeHeading", (s, a) => M.CameraRelativa = Convert.ToSingle(a[0]));
            G("GameplayCamera.RelativePitch", (s, a) => M.CameraInclinacao);
            S("GameplayCamera.RelativePitch", (s, a) => M.CameraInclinacao = Convert.ToSingle(a[0]));
            G("GameplayCamera.IsRendering", (s, a) => !M.Cena);
            G("GameplayCamera.IsAimCamActive", (s, a) => M.Apertado(Control.Aim));
            G("GameplayCamera.IsFirstPersonAimCamActive", (s, a) => false);
            G("GameplayCamera.FieldOfView", (s, a) => 50f);
            G("GameplayCamera.RightVector", (s, a) => new Coisa { Rumo = M.RumoDaCamera }.Direita);
        }

        // ---------- Modelos ----------

        private static void LigarModelos()
        {
            G("Model.IsValid", (s, a) => true);
            G("Model.IsInCdImage", (s, a) => true);
            G("Model.IsVehicle", (s, a) => Modelos.EhVeiculo((Model)s));
            G("Model.IsPed", (s, a) => Modelos.EhPessoa((Model)s));
            G("Model.IsHumanPed", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Humano);
            G("Model.IsAnimalPed", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Animal);
            G("Model.IsFemalePed", (s, a) => Modelos.Mulher((Model)s));
            G("Model.IsMalePed", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Humano && !Modelos.Mulher((Model)s));
            G("Model.IsCar", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Carro);
            G("Model.IsBike", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Moto);
            G("Model.IsMotorcycle", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Moto);
            G("Model.IsBicycle", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Bicicleta);
            G("Model.IsHelicopter", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Helicoptero);
            G("Model.IsPlane", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Aviao);
            G("Model.IsBoat", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Barco);
            G("Model.IsProp", (s, a) => Modelos.TipoDe((Model)s) == Modelos.Tipo.Objeto || Modelos.TipoDe((Model)s) == Modelos.Tipo.Desconhecido);
            G("Model.Dimensions", (s, a) => Modelos.Tamanho((Model)s));
        }
    }
}

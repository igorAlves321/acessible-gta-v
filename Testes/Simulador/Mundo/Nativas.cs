using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace Simulador
{
    /// <summary>As natives do jogo (Function.Call), uma por uma. Sem imitação, devolvem zero e ficam anotadas.</summary>
    public static class Nativas
    {
        private static Mundo M => Mundo.Atual;

        private static readonly Dictionary<Hash, Func<object[], object>> Tabela = new Dictionary<Hash, Func<object[], object>>();

        /// <summary>Quantas vezes cada native sem imitação foi chamada.</summary>
        public static readonly Dictionary<Hash, int> SemImitacao = new Dictionary<Hash, int>();

        private static void N(Hash h, Func<object[], object> f) => Tabela[h] = f;

        private static Coisa C(object o) => o is Player ? M.Eu : M.De(o) ?? (o is int h ? M.PeloHandle(h) : null);
        private static float F(object o) => Convert.ToSingle(o);
        private static int I(object o) => unchecked((int)Convert.ToInt64(o is Enum ? Convert.ChangeType(o, Enum.GetUnderlyingType(o.GetType())) : o));
        private static void Saida(object o, object valor) { if (o is OutputArgument s) s.Valor = valor; }

        public static void Ligar()
        {
            __Stub.Manipuladores["Function.Call"] = (s, a) =>
            {
                var hash = (Hash)a[0];
                // Function.Call tem sobrecargas com a lista (params) e com argumentos soltos.
                object[] args = a.Skip(1).SelectMany(x => x is InputArgument[] lista ? lista : new[] { (InputArgument)x })
                    .Select(x => x?.Valor).ToArray();
                if (Tabela.TryGetValue(hash, out var f))
                    return f(args);
                SemImitacao.TryGetValue(hash, out int n);
                SemImitacao[hash] = n + 1;
                return null;
            };

            // Estado do jogo
            N(Hash.IS_CUTSCENE_PLAYING, a => M.Cena);
            N(Hash.IS_CUTSCENE_ACTIVE, a => M.Cena);
            N(Hash.HAS_THIS_CUTSCENE_LOADED, a => M.Cena && string.Equals(a[0] as string, M.NomeDaCena, StringComparison.OrdinalIgnoreCase));
            N(Hash.GET_CUTSCENE_TIME, a => M.Cena ? M.TempoDaCena - M.CenaComecouEm : 0);
            N(Hash.GET_CUTSCENE_TOTAL_DURATION, a => 0);
            N(Hash.GET_CUTSCENE_CONCAT_SECTION_PLAYING, a => 0);
            N(Hash.IS_PLAYER_SWITCH_IN_PROGRESS, a => false);
            N(Hash.IS_PLAYER_BEING_ARRESTED, a => M.Algemado);
            N(Hash.IS_PAUSE_MENU_ACTIVE, a => false);
            N(Hash.IS_WARNING_MESSAGE_ACTIVE, a => false);
            N(Hash.IS_MISSION_COMPLETE_PLAYING, a => M.MusicaDeConclusao);
            N(Hash.IS_USING_KEYBOARD_AND_MOUSE, a => true);
            N(Hash.IS_SUBTITLE_PREFERENCE_SWITCHED_ON, a => true);
            N(Hash.IS_MESSAGE_BEING_DISPLAYED, a => M.LegendaNaTela);
            N(Hash.IS_HELP_MESSAGE_BEING_DISPLAYED, a => M.AjudaNaTela);
            N(Hash.IS_SCRIPTED_CONVERSATION_ONGOING, a => M.LegendaNaTela);
            N(Hash.IS_MOBILE_PHONE_CALL_ONGOING, a => false);
            N(Hash.NETWORK_IS_SESSION_STARTED, a => false);
            N(Hash.NETWORK_IS_IN_TRANSITION, a => false);
            N(Hash.NETWORK_IS_TRANSITION_STARTED, a => false);
            N(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, a => M.ScriptsRodando.Contains(I(a[0])) ? 1 : 0);
            N(Hash.DOES_LATEST_BRIEF_STRING_EXIST, a => false);
            N(Hash.STAT_GET_INT, a => { Saida(a[1], 0); return false; });
            N(Hash.STAT_GET_FLOAT, a => { Saida(a[1], 0f); return false; });
            N(Hash.GET_PLAYER_RADIO_STATION_INDEX, a => 255);
            N(Hash.GET_ACTUAL_SCREEN_RESOLUTION, a => { Saida(a[0], 1920); Saida(a[1], 1080); return null; });

            // Controles
            N(Hash.IS_CONTROL_PRESSED, a => M.Apertado((Control)I(a[1])));
            N(Hash.IS_DISABLED_CONTROL_PRESSED, a => M.Apertado((Control)I(a[1])));
            N(Hash.IS_CONTROL_JUST_PRESSED, a => M.AcabouDeApertar((Control)I(a[1])));
            N(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, a => M.AcabouDeApertar((Control)I(a[1])));
            N(Hash.GET_DISABLED_CONTROL_NORMAL, a => M.Valor((Control)I(a[1])));
            N(Hash.DISABLE_CONTROL_ACTION, a => { M.Desligados.Add((Control)I(a[1])); return null; });
            N(Hash.ENABLE_CONTROL_ACTION, a => null);
            N(Hash.DISABLE_ALL_CONTROL_ACTIONS, a => null);
            N(Hash.SET_CONTROL_VALUE_NEXT_FRAME, a => { M.ValoresDoMod[(Control)I(a[1])] = F(a[2]); return true; });
            N(Hash.GET_CONTROL_INSTRUCTIONAL_BUTTONS_STRING, a => TeclaDoControle((Control)I(a[1])));

            // Lugar
            N(Hash.GET_STREET_NAME_AT_COORD, a =>
            {
                var p = new Vector3(F(a[0]), F(a[1]), F(a[2]));
                Regiao r = M.RegiaoEm(p);
                Saida(a[3], r == null ? 0 : Model.Joaat("rua:" + r.Rua));
                Saida(a[4], r?.Cruzamento == null ? 0 : Model.Joaat("rua:" + r.Cruzamento));
                return null;
            });
            N(Hash.GET_STREET_NAME_FROM_HASH_KEY, a =>
            {
                int h = I(a[0]);
                foreach (Regiao r in M.Regioes)
                {
                    if (Model.Joaat("rua:" + r.Rua) == h) return r.Rua;
                    if (r.Cruzamento != null && Model.Joaat("rua:" + r.Cruzamento) == h) return r.Cruzamento;
                }
                return "";
            });
            N(Hash.GET_NAME_OF_ZONE, a => M.RegiaoEm(new Vector3(F(a[0]), F(a[1]), F(a[2])))?.CodigoDoBairro ?? "");
            N(Hash.GET_HASH_OF_MAP_AREA_AT_COORDS, a => 0);
            N(Hash.GET_INTERIOR_FROM_ENTITY, a => 0);
            N(Hash.GET_INTERIOR_AT_COORDS, a => 0);
            N(Hash.GET_GROUND_Z_FOR_3D_COORD, a => { Saida(a[3], Api.ChaoEm(new Vector3(F(a[0]), F(a[1]), 0))); return true; });
            N(Hash.GET_APPROX_HEIGHT_FOR_POINT, a => Api.ChaoEm(new Vector3(F(a[0]), F(a[1]), 0)));
            N(Hash.GET_APPROX_FLOOR_FOR_POINT, a => Api.ChaoEm(new Vector3(F(a[0]), F(a[1]), 0)));
            N(Hash.GET_WATER_HEIGHT, a => false);
            N(Hash.GET_WATER_HEIGHT_NO_WAVES, a => false);
            N(Hash.IS_POINT_ON_ROAD, a => true);
            N(Hash.ARE_NODES_LOADED_FOR_AREA, a => true);
            N(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, a => true);
            N(Hash.CALCULATE_TRAVEL_DISTANCE_BETWEEN_POINTS, a => new Vector3(F(a[0]), F(a[1]), F(a[2])).DistanceTo(new Vector3(F(a[3]), F(a[4]), F(a[5]))));
            N(Hash.GET_CLOSEST_VEHICLE_NODE, a => { Saida(a[3], new Vector3(F(a[0]), F(a[1]), F(a[2]))); return true; });
            N(Hash.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING, a => { Saida(a[3], new Vector3(F(a[0]), F(a[1]), F(a[2]))); Saida(a[4], 0f); return true; });
            N(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, a => { Saida(a[4], new Vector3(F(a[0]), F(a[1]), F(a[2]))); Saida(a[5], 0f); return true; });
            N(Hash.GENERATE_DIRECTIONS_TO_COORD, a => { Saida(a[4], 0f); Saida(a[5], 0f); Saida(a[6], 0f); return 0; });

            // Pessoas
            N(Hash.GET_PED_TYPE, a => C(a[0])?.Lado == Lado.Policia ? 6 : 4);
            N(Hash.IS_PED_IN_COMBAT, a => C(a[0])?.Lado == Lado.Inimigo && !C(a[0]).Morta);
            N(Hash.IS_PED_ARMED, a => C(a[0])?.Arma != (uint)WeaponHash.Unarmed);
            N(Hash.IS_PED_CUFFED, a => false);
            N(Hash.IS_PED_SPRINTING, a => false);
            N(Hash.IS_PED_USING_SCENARIO, a => false);
            N(Hash.IS_PED_USING_ANY_SCENARIO, a => false);
            N(Hash.IS_PED_RUNNING_MOBILE_PHONE_TASK, a => false);
            N(Hash.IS_PED_GROUP_MEMBER, a => C(a[0])?.Lado == Lado.Amigo);
            N(Hash.GET_PED_ALERTNESS, a => 0);
            N(Hash.GET_PED_STEALTH_MOVEMENT, a => false);
            N(Hash.GET_RELATIONSHIP_BETWEEN_PEDS, a => C(a[0])?.Lado == Lado.Inimigo ? 5 : 3);
            N(Hash.GET_PLAYER_GROUP, a => 1);
            N(Hash.GET_GROUP_SIZE, a => { Saida(a[1], 0); Saida(a[2], 0); return null; });
            N(Hash.IS_ENTITY_A_MISSION_ENTITY, a => C(a[0])?.DaMissao ?? false);
            N(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, a => true);
            N(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY_IN_FRONT, a => true);
            N(Hash.GET_SCRIPT_TASK_STATUS, a => C(a[0])?.Tarefa != null ? 1 : 7);
            N(Hash.GET_IS_TASK_ACTIVE, a => false); // escada, cobertura, paraquedas: nada disso no mundo falso
            N(Hash.GET_CURRENT_PED_VEHICLE_WEAPON, a => { Saida(a[1], 0); return false; });

            // Tarefas mandadas por native (o piloto do mod usa estas)
            N(Hash.TASK_PUT_PED_DIRECTLY_INTO_COVER, a => { if (C(a[0]) == M.Eu) { M.EmCobertura = true; M.Contar("o mod encostou o personagem na proteção"); } return null; });
            N(Hash.TASK_GO_TO_COORD_WHILE_AIMING_AT_ENTITY, a =>
            {
                Coisa c = C(a[0]);
                bool mirava = (c.Tarefa as IrAPe)?.MiraEm == C(a[4]);
                c.Tarefa = new IrAPe { Alvo = new Vector3(F(a[1]), F(a[2]), F(a[3])), Velocidade = 4f, Chegada = Math.Max(0.5f, F(a[7])), MiraEm = C(a[4]), Atira = Convert.ToBoolean(a[6]), Nome = "ir a pé mirando em " + C(a[4]) };
                if (c == M.Eu && !mirava) M.Contar("o mod mandou o personagem: " + c.Tarefa.Nome);
                return null;
            });
            N(Hash.TASK_GO_STRAIGHT_TO_COORD, a =>
            {
                Coisa c = C(a[0]);
                var alvo = new Vector3(F(a[1]), F(a[2]), F(a[3]));
                float vel = F(a[4]);
                c.Tarefa = new IrAPe { Alvo = alvo, Velocidade = vel >= 2f ? 5f : 1.5f, Chegada = 0.3f, Nome = $"ir reto até ({alvo.X:0}, {alvo.Y:0})" };
                if (c == M.Eu) M.Contar("o mod mandou o personagem: " + c.Tarefa.Nome);
                return null;
            });
            N(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, a =>
            {
                Coisa c = C(a[0]);
                var alvo = new Vector3(F(a[1]), F(a[2]), F(a[3]));
                float vel = F(a[4]);
                c.Tarefa = new IrAPe { Alvo = alvo, Velocidade = vel >= 3f ? 7f : vel >= 2f ? 5f : 1.5f, Chegada = Math.Max(0.5f, a.Length > 6 ? F(a[6]) : 1f), Nome = $"ir a pé até ({alvo.X:0}, {alvo.Y:0})" };
                if (c == M.Eu) M.Contar("o mod mandou o personagem: " + c.Tarefa.Nome);
                return null;
            });
            N(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, a =>
            {
                Coisa c = C(a[0]);
                var alvo = new Vector3(F(a[2]), F(a[3]), F(a[4]));
                c.Tarefa = new Dirigir { Alvo = alvo, Velocidade = F(a[5]), Chegada = Math.Max(3f, F(a[7])), Nome = $"dirigir até ({alvo.X:0}, {alvo.Y:0}) a {F(a[5]) * 3.6f:0} km/h" };
                if (c == M.Eu) M.Contar("o mod mandou o personagem: " + c.Tarefa.Nome);
                return null;
            });
            N(Hash.TASK_VEHICLE_DRIVE_WANDER, a =>
            {
                Coisa c = C(a[0]);
                c.Tarefa = new Dirigir { Alvo = null, Velocidade = F(a[2]), Nome = $"dirigir à toa a {F(a[2]) * 3.6f:0} km/h" };
                if (c == M.Eu) M.Contar("o mod mandou o personagem: " + c.Tarefa.Nome);
                return null;
            });
            N(Hash.TASK_VEHICLE_MISSION_COORS_TARGET, a =>
            {
                Coisa c = C(a[0]);
                var alvo = new Vector3(F(a[2]), F(a[3]), F(a[4]));
                c.Tarefa = new Dirigir { Alvo = alvo, Velocidade = F(a[6]), Chegada = Math.Max(3f, F(a[8])), Nome = $"missão de veículo até ({alvo.X:0}, {alvo.Y:0})" };
                if (c == M.Eu) M.Contar("o mod mandou o personagem: " + c.Tarefa.Nome);
                return null;
            });
            N(Hash.TASK_VEHICLE_TEMP_ACTION, a => null);
            N(Hash.GET_VEHICLE_ESTIMATED_MAX_SPEED, a => 45f);
            N(Hash.GET_VEHICLE_MAX_TRACTION, a => 2.2f);
            N(Hash.GET_POS_ALONG_GPS_TYPE_ROUTE, a =>
            {
                // Sem ruas no mundo falso, a rota é a linha reta até o waypoint.
                if (M.Waypoint == null || I(a[3]) != 0) return false;
                Vector3 falta = M.Waypoint.Value - M.Eu.Onde;
                falta.Z = 0;
                Saida(a[0], M.Eu.Onde + falta.Normalized * Math.Min(falta.Length(), F(a[2])));
                return true;
            });
            N(Hash.SET_DRIVE_TASK_CRUISE_SPEED, a =>
            {
                Coisa c = C(a[0]);
                if (c?.Tarefa is Dirigir d) d.Velocidade = F(a[1]);
                if (c?.Tarefa is Perseguir p) p.Velocidade = F(a[1]);
                return null;
            });
            N(Hash.TASK_FOLLOW_TO_OFFSET_OF_ENTITY, a =>
            {
                Coisa c = C(a[0]), alvo = C(a[1]);
                c.Tarefa = new IrAPe { Alvo = alvo.Onde, Velocidade = 5f, Chegada = 2f, Nome = "seguir a pé " + alvo };
                return null;
            });

            foreach (Hash h in new[] { Hash.SET_PED_PATH_MAY_ENTER_WATER, Hash.SET_DRIVER_ABILITY, Hash.SET_DRIVER_AGGRESSIVENESS,
                         Hash.SET_DRIVER_RACING_MODIFIER, Hash.SET_PED_KEEP_TASK, Hash.SET_PED_COMBAT_ATTRIBUTES, Hash.SET_PED_COMBAT_RANGE,
                         Hash.SET_PED_COMBAT_MOVEMENT, Hash.STOP_CONTROL_SHAKE, Hash.SET_CONTROL_SHAKE, Hash.PLAY_SOUND_FRONTEND,
                         Hash.REQUEST_COLLISION_AT_COORD, Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, Hash.STOP_FIRE_IN_RANGE,
                         Hash.STOP_ENTITY_FIRE, Hash.SET_CAN_ATTACK_FRIENDLY, Hash.SET_PED_INFINITE_AMMO_CLIP, Hash.SET_PED_FLEE_ATTRIBUTES })
                N(h, a => null);

            // Fogo, incidentes, veículos
            N(Hash.GET_NUMBER_OF_FIRES_IN_RANGE, a => 0);
            N(Hash.GET_CLOSEST_FIRE_POS, a => false);
            N(Hash.IS_VEHICLE_TYRE_BURST, a => false);
            N(Hash.IS_ANY_VEHICLE_NEAR_POINT, a => M.Veiculos.Any(v => v.Posicao.DistanceTo(new Vector3(F(a[0]), F(a[1]), F(a[2]))) <= F(a[3])));
            N(Hash.GET_VEHICLE_NUMBER_OF_PASSENGERS, a => C(a[0])?.Ocupantes.Count(o => o.Assento != -1) ?? 0);
            N(Hash.IS_VEHICLE_ATTACHED_TO_TRAILER, a => false);
            N(Hash.GET_ACTIVE_VEHICLE_MISSION_TYPE, a => 0);
            N(Hash.GET_BLIP_INFO_ID_DISPLAY, a => 2);
            N(Hash.GET_BLIP_HUD_COLOUR, a => 0);
            N(Hash.GET_MAIN_PLAYER_BLIP_ID, a => 0);
            N(Hash.GET_RENDERING_CAM, a => -1);
            N(Hash.GET_FINAL_RENDERED_CAM_COORD, a => M.Eu.Onde - M.DirecaoDaCamera * 3f);
            N(Hash.GET_FINAL_RENDERED_CAM_ROT, a => new Vector3(M.CameraInclinacao, 0, M.RumoDaCamera));
            N(Hash.GET_FINAL_RENDERED_CAM_FOV, a => 50f);
            N(Hash.ARE_PLAYER_STARS_GREYED_OUT, a => false);
            N(Hash.ARE_PLAYER_FLASHING_STARS_ABOUT_TO_DROP, a => false);
            N(Hash.IS_SPECIAL_ABILITY_METER_FULL, a => false);
            N(Hash.HAS_SCALEFORM_MOVIE_FILENAME_LOADED, a => false);
            N(Hash.DOOR_SYSTEM_FIND_EXISTING_DOOR, a => false);
        }

        /// <summary>A tecla que o jogo diria pra cada controle, no teclado padrão do PC.</summary>
        private static string TeclaDoControle(Control c) => c switch
        {
            Control.MoveUpOnly or Control.VehicleAccelerate or Control.MoveUp => "t_W",
            Control.MoveDownOnly or Control.VehicleBrake or Control.MoveDown => "t_S",
            Control.MoveLeftOnly or Control.VehicleMoveLeftOnly or Control.MoveLeft => "t_A",
            Control.MoveRightOnly or Control.VehicleMoveRightOnly or Control.MoveRight => "t_D",
            Control.MoveUpDown or Control.VehicleMoveUpDown => "t_W%t_S",
            Control.MoveLeftRight or Control.VehicleMoveLeftRight => "t_A%t_D",
            Control.Enter or Control.VehicleExit => "t_F",
            Control.Context or Control.VehicleHorn => "t_E",
            Control.Jump => "b_2000",
            Control.Sprint => "b_1000",
            Control.Cover => "t_Q",
            Control.Reload => "t_R",
            Control.Aim or Control.VehicleAim => "b_101",
            Control.Attack or Control.VehicleAttack => "b_100",
            Control.FrontendAccept or Control.PhoneSelect => "b_1003",
            Control.FrontendCancel or Control.PhoneCancel => "b_1004",
            Control.FrontendY => "b_1008",
            Control.Phone or Control.PhoneUp => "b_194",
            Control.VehicleHandbrake => "b_2000",
            Control.CharacterWheel => "b_1015",
            _ => "",
        };
    }
}

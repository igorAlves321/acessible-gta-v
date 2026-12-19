using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A tela de configurar teclas: o nome de cada linha e a tecla que está nela
    /// agora, perguntada ao jogo.
    /// </summary>
    internal static class TeclasDoJogo
    {
        private sealed class Grupo
        {
            public string Nome;
            public Tuple<string, Control>[] Linhas;
        }

        // Pelos números que o menu dá a cada grupo. As linhas estão na ordem da tela.
        private static readonly Dictionary<int, Grupo> Grupos = new Dictionary<int, Grupo>
        {
            [1715872] = Novo("Geral",
                Linha("Pausar", Control.FrontendPause),
                Linha("Trocar câmera", Control.NextCamera),
                Linha("Zoom do radar", Control.MultiplayerInfo),
                Linha("Habilidade especial", Control.SpecialAbilityPC),
                Linha("Roda de personagens", Control.CharacterWheel),
                Linha("Trocar pra Michael", Control.SelectCharacterMichael),
                Linha("Trocar pra Franklin", Control.SelectCharacterFranklin),
                Linha("Trocar pra Trevor", Control.SelectCharacterTrevor),
                Linha("Trocar pro GTA Online", Control.SelectCharacterMultiplayer),
                Linha("Menu de interação", Control.InteractionMenu),
                Linha("Começar ou parar gravação", Control.ReplayStartStopRecording),
                Linha("Começar ou parar replay", Control.ReplayStartStopRecordingSecondary),
                Linha("Cancelar gravação", Control.SaveReplayClip),
                Linha("Painel da Rockstar", Control.FrontendSocialClub),
                Linha("Interagir", Control.Context)),
            [617157548] = Novo("Movimento",
                Linha("Andar pra frente", Control.MoveUpOnly),
                Linha("Andar pra trás", Control.MoveDownOnly),
                Linha("Andar pra esquerda", Control.MoveLeftOnly),
                Linha("Andar pra direita", Control.MoveRightOnly),
                Linha("Correr", Control.Sprint),
                Linha("Pular", Control.Jump),
                Linha("Entrar no veículo", Control.Enter),
                Linha("Andar escondido", Control.Duck),
                Linha("Olhar pra trás", Control.LookBehind)),
            [-1446082399] = Novo("Combate",
                Linha("Mirar", Control.Aim),
                Linha("Cobertura", Control.Cover),
                Linha("Jogar granada", Control.ThrowGrenade),
                Linha("Golpe leve", Control.MeleeAttackLight),
                Linha("Golpe forte", Control.MeleeAttackHeavy),
                Linha("Esquivar", Control.MeleeBlock),
                Linha("Atirar", Control.Attack),
                Linha("Recarregar", Control.Reload),
                Linha("Acessório da arma", Control.WeaponSpecial2),
                Linha("Aproximar a mira", Control.SniperZoomInOnly),
                Linha("Afastar a mira", Control.SniperZoomOutOnly)),
            [2130790370] = Novo("Escolha de armas",
                Linha("Roda de armas", Control.SelectWeapon),
                Linha("Próxima arma", Control.SelectNextWeapon),
                Linha("Arma anterior", Control.SelectPrevWeapon),
                Linha("Próxima arma do tipo", Control.WeaponWheelNext),
                Linha("Arma anterior do tipo", Control.WeaponWheelPrev),
                Linha("Desarmado", Control.SelectWeaponUnarmed),
                Linha("Arma branca", Control.SelectWeaponMelee),
                Linha("Escopeta", Control.SelectWeaponShotgun),
                Linha("Arma pesada", Control.SelectWeaponHeavy),
                Linha("Arma especial", Control.SelectWeaponSpecial),
                Linha("Pistola", Control.SelectWeaponHandgun),
                Linha("Submetralhadora", Control.SelectWeaponSmg),
                Linha("Fuzil", Control.SelectWeaponAutoRifle),
                Linha("Rifle de precisão", Control.SelectWeaponSniper)),
            [742066034] = Novo("Veículos em geral",
                Linha("Sair do veículo", Control.VehicleExit),
                Linha("Próxima arma do veículo", Control.VehicleSelectNextWeapon),
                Linha("Arma anterior do veículo", Control.VehicleSelectPrevWeapon),
                Linha("Olhar pra trás", Control.VehicleLookBehind),
                Linha("Próxima rádio", Control.VehicleNextRadio),
                Linha("Rádio anterior", Control.VehiclePrevRadio),
                Linha("Próxima música da rádio própria", Control.VehicleNextRadioTrack),
                Linha("Música anterior da rádio própria", Control.VehiclePrevRadioTrack),
                Linha("Câmera de cinema", Control.VehicleCinCam),
                Linha("Roda de rádios", Control.VehicleRadioWheel),
                Linha("Câmera lenta de cinema", Control.CinematicSlowMo),
                Linha("Abaixar", Control.VehicleDuck),
                Linha("Acelerar câmera lenta do salto", Control.VehicleCinematicUpOnly),
                Linha("Desacelerar câmera lenta do salto", Control.VehicleCinematicDownOnly),
                Linha("Faróis", Control.VehicleHeadlight)),
            [-1136676521] = Novo("Carros, motos e barcos",
                Linha("Acelerar", Control.VehicleAccelerate),
                Linha("Frear", Control.VehicleBrake),
                Linha("Virar à esquerda", Control.VehicleMoveLeftOnly),
                Linha("Virar à direita", Control.VehicleMoveRightOnly),
                Linha("Inclinar pra frente", Control.VehicleMoveUpOnly),
                Linha("Inclinar pra trás", Control.VehicleMoveDownOnly),
                Linha("Atirar do carro", Control.VehicleAttack),
                Linha("Mirar do carro", Control.VehicleAim),
                Linha("Freio de mão", Control.VehicleHandbrake),
                Linha("Buzina", Control.VehicleHorn),
                Linha("Correr de bicicleta", Control.VehiclePushbikeSprint),
                Linha("Freio dianteiro da bicicleta", Control.VehiclePushbikeFrontBrake),
                Linha("Segurar pra dirigir com o mouse", Control.VehicleMouseControlOverride)),
            [-1386001114] = Novo("Aeronaves",
                Linha("Mais potência", Control.VehicleFlyThrottleUp),
                Linha("Menos potência", Control.VehicleFlyThrottleDown),
                Linha("Virar à esquerda", Control.VehicleFlyYawLeft),
                Linha("Virar à direita", Control.VehicleFlyYawRight),
                Linha("Rolar à esquerda", Control.VehicleFlyRollLeftOnly),
                Linha("Rolar à direita", Control.VehicleFlyRollRightOnly),
                Linha("Inclinar pra frente", Control.VehicleFlyPitchUpOnly),
                Linha("Inclinar pra trás", Control.VehicleFlyPitchDownOnly),
                Linha("Atirar", Control.VehicleFlyAttack),
                Linha("Alvo à esquerda", Control.VehicleFlySelectTargetLeft),
                Linha("Alvo à direita", Control.VehicleFlySelectTargetRight),
                Linha("Trem de pouso", Control.VehicleFlyUnderCarriage),
                Linha("Gancho", Control.VehicleGrapplingHook),
                Linha("Câmera da arma", Control.VehicleFlyAttackCamera),
                Linha("Segurar pra voar com o mouse", Control.VehicleFlyMouseControlOverride)),
            [-1732779014] = Novo("Submarinos",
                Linha("Mais potência", Control.VehicleSubThrottleUp),
                Linha("Menos potência", Control.VehicleSubThrottleDown),
                Linha("Curva fechada à esquerda", Control.VehicleSubTurnHardLeft),
                Linha("Curva fechada à direita", Control.VehicleSubTurnHardRight),
                Linha("Virar à esquerda", Control.VehicleSubTurnLeftOnly),
                Linha("Virar à direita", Control.VehicleSubTurnRightOnly),
                Linha("Inclinar pra frente", Control.VehicleSubPitchUpOnly),
                Linha("Inclinar pra trás", Control.VehicleSubPitchDownOnly),
                Linha("Subir", Control.VehicleSubAscend),
                Linha("Descer", Control.VehicleSubDescend),
                Linha("Segurar pra dirigir com o mouse", Control.VehicleSubMouseControlOverride)),
            [1159667278] = Novo("Paraquedas",
                Linha("Inclinar pra frente", Control.ParachutePitchUpOnly),
                Linha("Inclinar pra trás", Control.ParachutePitchDownOnly),
                Linha("Virar à esquerda", Control.ParachuteTurnLeftOnly),
                Linha("Virar à direita", Control.ParachuteTurnRightOnly),
                Linha("Abrir", Control.ParachuteDeploy),
                Linha("Soltar", Control.ParachuteDetach),
                Linha("Freio esquerdo", Control.ParachuteBrakeLeft),
                Linha("Freio direito", Control.ParachuteBrakeRight),
                Linha("Pouso de precisão", Control.ParachutePrecisionLanding),
                Linha("Fumaça", Control.ParachuteSmoke)),
            [-714178518] = Novo("Celular",
                Linha("Pegar o celular", Control.Phone),
                Linha("Pra cima", Control.PhoneUp),
                Linha("Pra baixo", Control.PhoneDown),
                Linha("Pra esquerda", Control.PhoneLeft),
                Linha("Pra direita", Control.PhoneRight),
                Linha("Escolher", Control.PhoneSelect),
                Linha("Cancelar", Control.PhoneCancel),
                Linha("Opção", Control.PhoneOption),
                Linha("Opção especial", Control.PhoneExtraOption),
                Linha("Rolar pra frente", Control.PhoneScrollForward),
                Linha("Rolar pra trás", Control.PhoneScrollBackward),
                Linha("Modo da câmera", Control.PhoneCameraSelfie),
                Linha("Expressão na câmera", Control.PhoneCameraExpression),
                Linha("Grade da câmera", Control.PhoneCameraGrid),
                Linha("Foco da câmera", Control.PhoneCameraDOF),
                Linha("Travar foco da câmera", Control.PhoneCameraFocusLock)),

            // O mod é só do modo história: destes, só o nome do grupo.
            [-2136668137] = Novo("GTA Online"),
            [-1359152387] = Novo("Veículos do GTA Online"),
            [1992691743] = Novo("Criador de missões do GTA Online"),
            [-3000] = Novo("Restaurar todas as teclas"),
        };

        // Como o jogo escreve as teclas que não são uma letra.
        private static readonly Dictionary<string, string> TeclasEspeciais = new Dictionary<string, string>
        {
            ["b_100"] = "botão esquerdo do mouse",
            ["b_101"] = "botão direito do mouse",
            ["b_102"] = "botão do meio do mouse",
            ["b_115"] = "roda do mouse pra cima",
            ["b_116"] = "roda do mouse pra baixo",
            ["b_117"] = "roda do mouse",
            ["b_130"] = "menos do numérico",
            ["b_131"] = "mais do numérico",
            ["b_194"] = "seta pra cima",
            ["b_195"] = "seta pra baixo",
            ["b_196"] = "seta pra esquerda",
            ["b_197"] = "seta pra direita",
            ["b_198"] = "Delete",
            ["b_199"] = "Esc",
            ["b_200"] = "Insert",
            ["b_995"] = "sem tecla",
            ["b_1000"] = "Shift esquerdo",
            ["b_1002"] = "Tab",
            ["b_1003"] = "Enter",
            ["b_1004"] = "Backspace",
            ["b_1008"] = "Home",
            ["b_1009"] = "Page Up",
            ["b_1010"] = "Page Down",
            ["b_1012"] = "Caps Lock",
            ["b_1013"] = "Ctrl esquerdo",
            ["b_1014"] = "Ctrl direito",
            ["b_1015"] = "Alt esquerdo",
            ["b_2000"] = "Espaço",

            // Por extenso, porque o leitor de tela costuma pular pontuação.
            ["t_."] = "ponto",
            ["t_,"] = "vírgula",
            ["t_;"] = "ponto e vírgula",
            ["t_/"] = "barra",
            ["t_\\"] = "barra invertida",
            ["t_="] = "igual",
            ["t_-"] = "menos",
            ["t_'"] = "aspas simples",
            ["t_´"] = "acento agudo",
            ["t_`"] = "crase",
            ["t_~"] = "til",
            ["t_["] = "abre colchete",
            ["t_]"] = "fecha colchete",
        };

        private const string TeclaDesconhecida = "tecla desconhecida";
        private const int PrimeiraTeclaF = 170;
        private const int UltimaTeclaF = 181;
        private const int ZeroDoNumerico = 136;
        private const int NoveDoNumerico = 145;
        private const int GrupoDosMenus = 2;

        public static string NomeDoGrupo(int grupo) => Grupos.TryGetValue(grupo, out Grupo g) ? Texto.De(g.Nome) : null;

        /// <summary>O nome da linha e a tecla dela agora, ou null se a linha não está anotada.</summary>
        public static string Descrever(int grupo, int linha)
        {
            if (!Grupos.TryGetValue(grupo, out Grupo g) || linha < 0 || linha >= g.Linhas.Length)
                return null;

            return Texto.De(g.Linhas[linha].Item1) + ": " + TeclaDe(g.Linhas[linha].Item2);
        }

        private static string TeclaDe(Control controle)
        {
            string codigo = Function.Call<string>(
                Hash.GET_CONTROL_INSTRUCTIONAL_BUTTONS_STRING, GrupoDosMenus, (int)controle, true);
            return string.IsNullOrEmpty(codigo)
                ? Texto.De(TeclaDesconhecida)
                : codigo.Split('%').Select(NomeDaTecla).Aggregate((uma, outra) => Texto.De("{0} e {1}", uma, outra));
        }

        private static string NomeDaTecla(string codigo)
        {
            if (TeclasEspeciais.TryGetValue(codigo, out string nome))
                return Texto.De(nome);
            if (codigo.StartsWith("t_") && codigo.Length > 2)
                return codigo.Substring(2);
            if (!codigo.StartsWith("b_") || !int.TryParse(codigo.Substring(2), out int numero))
                return Texto.De(TeclaDesconhecida);
            if (numero >= PrimeiraTeclaF && numero <= UltimaTeclaF)
                return "F" + (numero - PrimeiraTeclaF + 1);
            if (numero >= ZeroDoNumerico && numero <= NoveDoNumerico)
                return Texto.De("{0} do numérico", numero - ZeroDoNumerico);

            return Texto.De(TeclaDesconhecida);
        }

        private static Grupo Novo(string nome, params Tuple<string, Control>[] linhas) =>
            new Grupo { Nome = nome, Linhas = linhas };

        private static Tuple<string, Control> Linha(string nome, Control controle) => Tuple.Create(nome, controle);
    }
}

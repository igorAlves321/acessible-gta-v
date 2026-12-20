using System;
using System.Collections.Generic;
using GTA;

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

        private const int GrupoDosMenus = 2;

        public static string NomeDoGrupo(int grupo) => Grupos.TryGetValue(grupo, out Grupo g) ? Texto.De(g.Nome) : null;

        /// <summary>O nome da linha e a tecla dela agora, ou null se a linha não está anotada.</summary>
        public static string Descrever(int grupo, int linha)
        {
            if (!Grupos.TryGetValue(grupo, out Grupo g) || linha < 0 || linha >= g.Linhas.Length)
                return null;

            return Texto.De(g.Linhas[linha].Item1) + ": " + TeclaDoJogo.De(g.Linhas[linha].Item2, GrupoDosMenus);
        }

        private static Grupo Novo(string nome, params Tuple<string, Control>[] linhas) =>
            new Grupo { Nome = nome, Linhas = linhas };

        private static Tuple<string, Control> Linha(string nome, Control controle) => Tuple.Create(nome, controle);
    }
}

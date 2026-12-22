using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O botão do controle que faz uma ação do jogo: "RB", "LT", "direcional pra cima".
    /// O jogo dá um código por botão. Os botões dos menus são fixos, então o mod pergunta
    /// os códigos deles e aprende qual é qual: assim vale também a disposição que o jogador
    /// escolheu nas configurações. Sem código conhecido, vale o botão de fábrica.
    /// </summary>
    internal static class BotaoDoControle
    {
        private const string AnalogicoEsquerdo = "analógico esquerdo";
        private const string AnalogicoDireito = "analógico direito";
        private const string Cima = "direcional pra cima";
        private const string Baixo = "direcional pra baixo";
        private const string Esquerda = "direcional pra esquerda";
        private const string Direita = "direcional pra direita";

        private const int GrupoDosMenus = 2;

        // Como o jogo começa o código de uma tecla de letra: aí a resposta foi a do teclado.
        private const string PrefixoDeLetra = "t_";

        private static readonly Dictionary<Control, string> DosMenus = new Dictionary<Control, string>
        {
            [Control.FrontendAccept] = "A",
            [Control.FrontendCancel] = "B",
            [Control.FrontendX] = "X",
            [Control.FrontendY] = "Y",
            [Control.FrontendLb] = "LB",
            [Control.FrontendRb] = "RB",
            [Control.FrontendLt] = "LT",
            [Control.FrontendRt] = "RT",
            [Control.FrontendLs] = "L3",
            [Control.FrontendRs] = "R3",
            [Control.FrontendUp] = Cima,
            [Control.FrontendDown] = Baixo,
            [Control.FrontendLeft] = Esquerda,
            [Control.FrontendRight] = Direita,
            [Control.FrontendPause] = "Start",
        };

        /// <summary>A disposição de fábrica. Só o que é certo: um botão trocado é pior que nenhum.</summary>
        private static readonly Dictionary<Control, string> DeFabrica = new Dictionary<Control, string>
        {
            // A pé
            [Control.LookLeftRight] = AnalogicoDireito,
            [Control.LookUpDown] = AnalogicoDireito,
            [Control.MoveLeftRight] = AnalogicoEsquerdo,
            [Control.MoveUpDown] = AnalogicoEsquerdo,
            [Control.MoveUpOnly] = AnalogicoEsquerdo,
            [Control.MoveDownOnly] = AnalogicoEsquerdo,
            [Control.MoveLeftOnly] = AnalogicoEsquerdo,
            [Control.MoveRightOnly] = AnalogicoEsquerdo,
            [Control.WeaponWheelLeftRight] = AnalogicoDireito,
            [Control.WeaponWheelUpDown] = AnalogicoDireito,
            [Control.CharacterWheel] = Baixo,
            [Control.Sprint] = "A",
            [Control.Jump] = "X",
            [Control.Enter] = "Y",
            [Control.Attack] = "RT",
            [Control.Aim] = "LT",
            [Control.AccurateAim] = "R3",
            [Control.LookBehind] = "R3",
            [Control.Phone] = Cima,
            [Control.Duck] = "L3",
            [Control.SelectWeapon] = "LB",
            [Control.Cover] = "RB",
            [Control.Reload] = "B",
            [Control.Talk] = Direita,
            [Control.Context] = Direita,
            [Control.ContextSecondary] = Esquerda,
            [Control.Detonate] = Esquerda,
            [Control.MeleeAttackLight] = "B",
            [Control.MeleeAttackHeavy] = "A",
            [Control.MeleeBlock] = "X",

            // Dirigindo
            [Control.VehicleMoveLeftRight] = AnalogicoEsquerdo,
            [Control.VehicleMoveUpDown] = AnalogicoEsquerdo,
            [Control.VehicleMoveLeftOnly] = AnalogicoEsquerdo,
            [Control.VehicleMoveRightOnly] = AnalogicoEsquerdo,
            [Control.VehicleAccelerate] = "RT",
            [Control.VehicleBrake] = "LT",
            [Control.VehicleHandbrake] = "RB",
            [Control.VehicleExit] = "Y",
            [Control.VehicleAim] = "LB",
            [Control.VehicleHorn] = "L3",
            [Control.VehicleHeadlight] = Direita,
            [Control.VehicleRadioWheel] = Esquerda,
            [Control.VehicleCinCam] = "B",
            [Control.VehicleLookBehind] = "R3",

            // Paraquedas e celular
            [Control.ParachuteDeploy] = "A",
            [Control.PhoneUp] = Cima,
            [Control.PhoneDown] = Baixo,
            [Control.PhoneLeft] = Esquerda,
            [Control.PhoneRight] = Direita,
            [Control.PhoneSelect] = "A",
            [Control.PhoneCancel] = "B",
        };

        private static Dictionary<string, string> _peloCodigo;

        // Cada um vai pro log uma vez só: a mesma ajuda aparece muitas vezes.
        private static readonly HashSet<Control> SemNome = new HashSet<Control>();

        /// <summary>O nome já traduzido, ou null se o mod não sabe.</summary>
        public static string De(Control controle, int grupo)
        {
            if (DosMenus.TryGetValue(controle, out string doMenu))
                return Texto.De(doMenu);

            string[] codigos = Codigo(controle, grupo).Split('%');
            string nome = PeloCodigo(codigos);
            if (nome != null)
                return nome;
            if (DeFabrica.TryGetValue(controle, out string deFabrica))
                return Texto.De(deFabrica);

            if (SemNome.Add(controle))
                Log.Info($"Botão do controle sem nome conhecido: {controle}, código {string.Join("%", codigos)}.");
            return null;
        }

        private static string PeloCodigo(string[] codigos)
        {
            Dictionary<string, string> conhecidos = AprenderCodigos();
            if (conhecidos == null || !codigos.All(conhecidos.ContainsKey))
                return null;

            return codigos.Distinct().Select(codigo => Texto.De(conhecidos[codigo]))
                .Aggregate((um, outro) => Texto.De("{0} e {1}", um, outro));
        }

        /// <summary>
        /// Null se as respostas não servem: vazias, repetidas ou de teclado, quando o jogador
        /// acabou de trocar. Aí tenta de novo na próxima vez.
        /// </summary>
        private static Dictionary<string, string> AprenderCodigos()
        {
            if (_peloCodigo != null)
                return _peloCodigo;

            var codigos = new Dictionary<string, string>();
            foreach (KeyValuePair<Control, string> botao in DosMenus)
            {
                string codigo = Codigo(botao.Key, GrupoDosMenus);
                if (codigo.Length == 0 || codigos.ContainsKey(codigo)
                    || codigo.StartsWith(PrefixoDeLetra, StringComparison.Ordinal))
                    return null;
                codigos[codigo] = botao.Value;
            }

            Log.Info("Botões do controle: " + string.Join(", ", codigos.Select(c => c.Key + "=" + c.Value)) + ".");
            return _peloCodigo = codigos;
        }

        private static string Codigo(Control controle, int grupo) =>
            Function.Call<string>(Hash.GET_CONTROL_INSTRUCTIONAL_BUTTONS_STRING, grupo, (int)controle, true) ?? "";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A tecla que está num controle do jogo agora, perguntada ao jogo, em palavras:
    /// "E", "Shift esquerdo", "botão direito do mouse". Segue o que o jogador mudou
    /// nas configurações de teclas.
    /// </summary>
    public static class TeclaDoJogo
    {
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

        // Grupo dos controles do jogador, a pé e dirigindo: é o das caixas de ajuda das missões.
        private const int GrupoDoJogador = 0;

        // Como o jogo abrevia, nos nomes dos botões dos textos, o que o Script Hook V .NET escreve por extenso.
        private static readonly Dictionary<string, string> Abreviacoes = new Dictionary<string, string>
        {
            ["VEH"] = "VEHICLE",
            ["LR"] = "LEFTRIGHT",
            ["UD"] = "UPDOWN",
            ["CELLPHONE"] = "PHONE",
            ["TWO"] = "2",
            ["POI"] = "POINTOFINTEREST",
        };

        // Os grupos de botões que um texto pode pedir de uma vez ("~INPUTGROUP_MOVE~").
        private static readonly Dictionary<string, Control[]> GruposDeBotoes = new Dictionary<string, Control[]>
        {
            ["MOVE"] = new[] { Control.MoveUpOnly, Control.MoveLeftOnly, Control.MoveDownOnly, Control.MoveRightOnly },
            ["LOOK"] = new[] { Control.LookLeftRight, Control.LookUpDown },
            ["WHEEL"] = new[] { Control.WeaponWheelLeftRight, Control.WeaponWheelUpDown },
            ["VEH_MOVE_ALL"] = new[]
            {
                Control.VehicleAccelerate, Control.VehicleMoveLeftOnly, Control.VehicleBrake, Control.VehicleMoveRightOnly,
            },
        };

        private const string PrefixoDoBotao = "INPUT_";
        private const string PrefixoDoGrupo = "INPUTGROUP_";
        private const string PrefixoDoVoo = "SCRIPTED_";

        private static Dictionary<string, Control> _controlesPeloNome;

        // Um nome que o mod não conhece vai pro log uma vez só: aparece de novo a cada caixa igual.
        private static readonly HashSet<string> NomesDesconhecidos = new HashSet<string>();

        /// <summary>
        /// A tecla de um botão escrito no texto do jogo, sem os tils: "INPUT_CONTEXT" vira "E",
        /// "INPUTGROUP_MOVE" vira "W, A, S e D". Null se o mod não conhece o nome ou a tecla.
        /// </summary>
        public static string DoBotaoNoTexto(string nome)
        {
            Control[] controles = ControlesDoNome(nome);
            if (controles == null)
            {
                if (NomesDesconhecidos.Add(nome))
                    Log.Info("Tecla do jogo: botão sem nome conhecido no texto: " + nome);
                return null;
            }

            var teclas = new List<string>();
            foreach (Control controle in controles)
            {
                if (!TentarDe(controle, GrupoDoJogador, out string tecla))
                    return null;
                if (!teclas.Contains(tecla))
                    teclas.Add(tecla);
            }

            return teclas.Count == 1
                ? teclas[0]
                : Texto.De("{0} e {1}", string.Join(", ", teclas.Take(teclas.Count - 1)), teclas[teclas.Count - 1]);
        }

        /// <summary>A tecla do controle pro jogador a pé ou dirigindo, ou false se o jogo não diz uma que o mod conheça.</summary>
        public static bool TentarDoJogador(Control controle, out string tecla) => TentarDe(controle, GrupoDoJogador, out tecla);

        private static bool TentarDe(Control controle, int grupo, out string tecla)
        {
            tecla = De(controle, grupo);
            return tecla.IndexOf(Texto.De(TeclaDesconhecida), StringComparison.Ordinal) < 0;
        }

        private static Control[] ControlesDoNome(string nome)
        {
            if (nome.StartsWith(PrefixoDoGrupo, StringComparison.Ordinal))
                return GruposDeBotoes.TryGetValue(nome.Substring(PrefixoDoGrupo.Length), out Control[] grupo) ? grupo : null;
            if (!nome.StartsWith(PrefixoDoBotao, StringComparison.Ordinal))
                return null;

            string[] partes = nome.Substring(PrefixoDoBotao.Length).Split('_');
            if (ControlesPeloNome().TryGetValue(Juntar(partes, 0), out Control controle))
                return new[] { controle };

            // "SCRIPTED_FLY_UD" é "FlyUpDown", mas "SCRIPTED_FLY_ZUP" é "ScriptedFlyZUp".
            bool doVoo = partes.Length > 1 && partes[0] + "_" == PrefixoDoVoo;
            return doVoo && ControlesPeloNome().TryGetValue(Juntar(partes, 1), out controle) ? new[] { controle } : null;
        }

        private static string Juntar(string[] partes, int desde) =>
            string.Concat(partes.Skip(desde).Select(p => Abreviacoes.TryGetValue(p, out string inteira) ? inteira : p)).ToLowerInvariant();

        private static Dictionary<string, Control> ControlesPeloNome()
        {
            if (_controlesPeloNome != null)
                return _controlesPeloNome;

            _controlesPeloNome = new Dictionary<string, Control>();
            foreach (Control controle in Enum.GetValues(typeof(Control)))
                _controlesPeloNome[controle.ToString().ToLowerInvariant()] = controle;
            return _controlesPeloNome;
        }

        /// <summary>
        /// A tecla do controle no grupo dado (0 = jogador a pé e dirigindo, 2 = menus).
        /// Duas teclas viram "W e S". Jogando no controle, o botão dele.
        /// </summary>
        public static string De(Control controle, int grupo)
        {
            if (!ControlesDoJogador.NoTecladoEMouse())
                return BotaoDoControle.De(controle, grupo) ?? Texto.De(TeclaDesconhecida);

            string codigo = Function.Call<string>(Hash.GET_CONTROL_INSTRUCTIONAL_BUTTONS_STRING, grupo, (int)controle, true);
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
    }
}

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

        /// <summary>
        /// A tecla do controle no grupo dado (0 = jogador a pé e dirigindo, 2 = menus).
        /// Duas teclas viram "W e S".
        /// </summary>
        public static string De(Control controle, int grupo)
        {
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

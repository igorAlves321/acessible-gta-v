using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>As duas listas de repetir, com os números que o jogo dá a elas.</summary>
    internal enum TipoDeMissao
    {
        Historia = 1,
        Estranhos = 7,
    }

    /// <summary>
    /// O que o script das listas de repetir missão guarda na memória. Os lugares e
    /// a regra dos nomes vieram de github.com/calamity-inc/GTA-V-Decompiled-Scripts
    /// (pausemenu_sp_repeat.c, 1.73-3889.0) e valem só pra essa versão.
    /// </summary>
    internal static class MemoriaDasMissoes
    {
        private const int VersaoConhecida = 3889;

        private const int TipoAberto = 80587;
        private const int MissaoFocada = 80604;
        private const int Missoes = 93249;
        private const int TotalDeMissoes = 94;
        private const int TamanhoDaMissao = 34;
        private const int CampoDoNome = 8;

        private const int Salvo = 114963;
        private const int CampoDasMissoes = 10025;
        private const int CampoDoTotalDeMissoes = 21;
        private const int CampoDosEstranhos = 18583;
        private const int CampoDoTotalDeEstranhos = 380;

        // Estas o jogo nomeia fora da regra.
        private const int PrimeiraSemPrefixo = 80;
        private const int UltimaSemPrefixo = 82;
        private const int ComPrefixoELetra = 90;

        // O código de cada missão de estranhos, na ordem do jogo. O nome é o texto "RC_" + código.
        private static readonly string[] CodigosDosEstranhos =
        {
            "ABI1", "ABI2", "BA1", "BA2", "BA3", "BA3A", "BA3C", "BA4", "DRE1",
            "EPS1", "EPS2", "EPS3", "EPS4", "EPS5", "EPS6", "EPS7", "EPS8",
            "EXT1", "EXT2", "EXT3", "EXT4", "FAN1", "FAN2", "FAN3", "HAO1", "HUN1", "HUN2",
            "JOS1", "JOS2", "JOS3", "JOS4", "MAU1", "MIN1", "MIN2", "MIN3", "MRS1", "MRS2",
            "NI1", "NI1A", "NI1B", "NI1C", "NI1D", "NI2", "NI3", "OME1", "OME2",
            "PA1", "PA2", "PA3", "PA3A", "PA3B", "PA4", "RAM1", "RAM2", "RAM3", "RAM4", "RAM5",
            "SAS1", "TON1", "TON2", "TON3", "TON4", "TON5",
        };

        public static bool DaPraLer =>
            MemoriaDoJogo.Versao == VersaoConhecida && Global(Missoes).ListaTem(TotalDeMissoes);

        /// <summary>Só com DaPraLer.</summary>
        public static bool TemPraRepetir(TipoDeMissao tipo)
        {
            GlobalVariable total = tipo == TipoDeMissao.Historia
                ? Global(Salvo).Campo(CampoDasMissoes).Campo(CampoDoTotalDeMissoes)
                : Global(Salvo).Campo(CampoDosEstranhos).Campo(CampoDoTotalDeEstranhos);
            return total.Inteiro() > 0;
        }

        /// <summary>O número da missão focada, ou -1 se a lista aberta não é esta. Só com DaPraLer.</summary>
        public static int Focada(TipoDeMissao tipo) =>
            Global(TipoAberto).Inteiro() == (int)tipo ? Global(MissaoFocada).Inteiro() : -1;

        /// <summary>O nome no idioma do jogo, ou null se não há. Só com DaPraLer.</summary>
        public static string Nome(TipoDeMissao tipo, int missao)
        {
            string chave = tipo == TipoDeMissao.Historia ? ChaveDaHistoria(missao) : ChaveDoEstranho(missao);
            string nome = chave == null ? null : TextoDoJogo.DaChave(chave);
            if (nome == null)
                Log.Erro("Repetir missão: sem nome pra " + tipo + " " + missao + ", chave " + (chave ?? "nenhuma") + ".");

            return nome;
        }

        private static string ChaveDaHistoria(int missao)
        {
            if (missao < 0 || missao >= TotalDeMissoes)
                return null;

            string codigo = Global(Missoes).GetArrayItem(missao, TamanhoDaMissao).Campo(CampoDoNome).Texto();
            if (string.IsNullOrEmpty(codigo))
                return null;
            if (missao >= PrimeiraSemPrefixo && missao <= UltimaSemPrefixo)
                return codigo + "A";

            return "M_" + codigo + (missao == ComPrefixoELetra ? "A" : "");
        }

        private static string ChaveDoEstranho(int missao) =>
            missao >= 0 && missao < CodigosDosEstranhos.Length ? "RC_" + CodigosDosEstranhos[missao] : null;

        private static GlobalVariable Global(int indice) => GlobalVariable.Get(indice);
    }
}

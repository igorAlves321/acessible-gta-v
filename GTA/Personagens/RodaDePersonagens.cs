using System.Collections.Generic;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Os lugares da roda, com os números que o jogo dá a eles.</summary>
    internal enum LugarNaRoda
    {
        Franklin = 0,
        Trevor = 1,
        Online = 2,
        Michael = 3,
    }

    /// <summary>
    /// A roda de trocar de personagem. Nenhuma função do jogo diz quem está
    /// destacado: isso fica na memória do script dela, num lugar que muda a cada
    /// versão do jogo. Sem lugar conhecido, ou se o que está lá não tem cara de
    /// roda, a resposta é que não dá pra ler.
    /// </summary>
    internal sealed class RodaDePersonagens
    {
        // Versão do jogo e onde a roda começa. Versão nova do jogo é uma linha aqui.
        // Vieram de github.com/calamity-inc/GTA-V-Decompiled-Scripts (selector.c).
        // Só o da 3889 foi conferido no jogo.
        private static readonly Dictionary<int, int> InicioPorVersao = new Dictionary<int, int>
        {
            [2944] = 23251,
            [3504] = 23831,
            [3570] = 23992,
            [3751] = 24390,
            [3889] = 24430,
        };

        private const int CampoDosLugares = 19;
        private const int CampoDoDestacado = 69;
        private const int CampoDoModo = 104;
        private const int ModoAberta = 4;
        private const int TotalDeLugares = 4;
        private const int LugarLiberado = 1;

        private readonly int? _inicio;

        public RodaDePersonagens()
        {
            int versao = MemoriaDoJogo.Versao;
            if (InicioPorVersao.TryGetValue(versao, out int inicio))
                _inicio = inicio;
            else
                Log.Erro("Roda de personagens: a versão " + versao + " do jogo não está anotada.");
        }

        /// <summary>Se esta versão do jogo deixa ler a roda.</summary>
        public bool DaPraLer => _inicio != null && Campo(CampoDosLugares).Read<int>() == TotalDeLugares;

        /// <summary>O lugar destacado, ou null com a roda fechada. Só com DaPraLer.</summary>
        public LugarNaRoda? Destacado()
        {
            if (Campo(CampoDoModo).Read<int>() != ModoAberta)
                return null;

            int lugar = Campo(CampoDoDestacado).Read<int>();
            return lugar >= 0 && lugar < TotalDeLugares ? (LugarNaRoda)lugar : (LugarNaRoda?)null;
        }

        /// <summary>Se a história já deixa trocar pra esse lugar agora. Só com DaPraLer.</summary>
        public bool Liberado(LugarNaRoda lugar) =>
            Campo(CampoDosLugares).GetArrayItem((int)lugar, 1).Read<int>() == LugarLiberado;

        private GlobalVariable Campo(int campo) => GlobalVariable.Get(_inicio.Value).GetStructField(campo);
    }
}

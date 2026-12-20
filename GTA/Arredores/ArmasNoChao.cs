using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Reconhece arma largada no chão pelo modelo do objeto: o jogo usa o modelo
    /// da própria arma no item de pegar. Os modelos são perguntados ao jogo, nenhum
    /// fica escrito no mod.
    /// </summary>
    internal static class ArmasNoChao
    {
        private static Dictionary<int, WeaponHash> _armaPorModelo;

        /// <summary>O nome da arma que o objeto é, vindo do jogo, ou null se não é arma ou não tem nome.</summary>
        public static string Nome(Prop objeto)
        {
            if (!ArmaPorModelo.TryGetValue(objeto.Model.Hash, out WeaponHash arma))
                return null;

            WeaponAsset asset = arma;
            return TextoDoJogo.Ler(() => asset.LocalizedName);
        }

        // Montado na primeira vez, porque são uma centena de perguntas ao jogo.
        private static Dictionary<int, WeaponHash> ArmaPorModelo => _armaPorModelo ??= Montar();

        private static Dictionary<int, WeaponHash> Montar()
        {
            var tabela = new Dictionary<int, WeaponHash>();
            foreach (WeaponHash arma in Enum.GetValues(typeof(WeaponHash)))
            {
                int modelo = Function.Call<int>(Hash.GET_WEAPONTYPE_MODEL, (uint)arma);
                if (modelo != 0 && !tabela.ContainsKey(modelo))
                    tabela.Add(modelo, arma);
            }

            return tabela;
        }
    }
}

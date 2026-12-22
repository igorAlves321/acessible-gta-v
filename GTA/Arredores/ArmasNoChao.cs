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

        /// <summary>É arma, e a pessoa não tem ela ou tem munição faltando.</summary>
        public static bool Falta(Prop objeto, Ped pessoa)
        {
            if (!ArmaPorModelo.TryGetValue(objeto.Model.Hash, out WeaponHash arma))
                return false;
            if (!pessoa.Weapons.HasWeapon(arma))
                return true;

            var maxima = new OutputArgument();
            return Function.Call<bool>(Hash.GET_MAX_AMMO, pessoa, (uint)arma, maxima)
                && Function.Call<int>(Hash.GET_AMMO_IN_PED_WEAPON, pessoa, (uint)arma) < maxima.GetResult<int>();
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

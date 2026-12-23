using System;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Que arma usar conforme a distância do inimigo. Explosivo e arma de choque ficam de fora:
    /// um pegaria os amigos, e a outra só atira de perto e uma vez.
    /// </summary>
    internal static class EscolhaDeArma
    {
        private const float DePertoM = 10f;
        private const float DeLongeM = 40f;

        /// <summary>Trocar custa tempo: só por uma arma que vale bem mais que a da mão.</summary>
        private const float VantagemPraTrocar = 1f;

        private static readonly WeaponHash[] TodasAsArmas =
            Enum.GetValues(typeof(WeaponHash)).Cast<WeaponHash>().Distinct().ToArray();

        /// <summary>A melhor que o jogador tem com munição, ou null.</summary>
        public static Weapon Melhor(Ped jogador, float distancia)
        {
            Weapon melhor = null;
            foreach (WeaponHash hash in TodasAsArmas)
            {
                if (!jogador.Weapons.HasWeapon(hash))
                    continue;

                Weapon arma = jogador.Weapons[hash];
                if (Nota(arma, distancia) > (melhor == null ? 0f : Nota(melhor, distancia)))
                    melhor = arma;
            }

            return melhor;
        }

        public static bool ValeTrocar(Weapon atual, Weapon outra, float distancia) =>
            outra.Hash != atual.Hash && Nota(outra, distancia) > Nota(atual, distancia) + VantagemPraTrocar;

        /// <summary>De 0 (não serve ou sem munição) a 5.</summary>
        private static float Nota(Weapon arma, float distancia)
        {
            if (arma.Ammo <= 0)
                return 0f;

            bool perto = distancia <= DePertoM;
            bool longe = distancia > DeLongeM;
            switch (arma.Group)
            {
                case WeaponGroup.AssaultRifle: return perto ? 4f : 5f;
                case WeaponGroup.MG: return perto ? 4f : 4.5f;
                case WeaponGroup.SMG: return perto ? 4f : longe ? 2f : 3.5f;
                case WeaponGroup.Shotgun: return perto ? 5.5f : longe ? 0.5f : 1f;
                case WeaponGroup.Pistol: return longe ? 1.5f : 2f;
                case WeaponGroup.Sniper: return perto ? 0.5f : 1f;
                default: return 0f;
            }
        }
    }
}

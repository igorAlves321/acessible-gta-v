using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Nome e munição de uma arma em palavras, iguais em todos os recursos.</summary>
    public static class Armas
    {
        /// <summary>Nome vindo do próprio jogo ("Pistola"), ou "desarmado".</summary>
        public static string Nome(Weapon arma)
        {
            return arma.Group == WeaponGroup.Unarmed
                ? Texto.De("desarmado")
                : NomeNoJogo(arma) ?? Texto.De("sem nome no jogo");
        }

        /// <summary>Nome vindo do próprio jogo ("Pistola"), ou null se ele não tiver um que sirva pra falar.</summary>
        public static string NomeNoJogo(Weapon arma) => TextoDoJogo.Ler(() => arma.LocalizedName);

        /// <summary>"12 no pente, 48 de reserva", ou só a quantidade no que é de arremessar.</summary>
        public static string Municao(Weapon arma)
        {
            switch (arma.Group)
            {
                case WeaponGroup.Unarmed:
                case WeaponGroup.Melee:
                    return Texto.De("esta arma não usa");
                case WeaponGroup.Thrown:
                    return arma.Ammo.ToString();
                default:
                    // Ammo é o total, contando o que já está no pente.
                    int noPente = arma.AmmoInClip;
                    return Texto.De("{0} no pente, {1} de reserva", noPente, Math.Max(0, arma.Ammo - noPente));
            }
        }

        /// <summary>Arma de fogo ou de choque: atira mirando e tem pente.</summary>
        public static bool EhDeFogo(Weapon arma)
        {
            switch (arma.Group)
            {
                case WeaponGroup.Pistol:
                case WeaponGroup.SMG:
                case WeaponGroup.AssaultRifle:
                case WeaponGroup.MG:
                case WeaponGroup.Shotgun:
                case WeaponGroup.Sniper:
                case WeaponGroup.Stungun:
                case WeaponGroup.Heavy:
                    return true;
                default:
                    return false;
            }
        }
    }
}

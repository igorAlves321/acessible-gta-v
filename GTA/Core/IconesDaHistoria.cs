using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Os ícones do mapa que são o começo de uma missão da história: a letra de quem dá a missão, ou o golpe.</summary>
    public static class IconesDaHistoria
    {
        private static readonly HashSet<BlipSprite> Icones = new HashSet<BlipSprite>
        {
            BlipSprite.Simeon,
            BlipSprite.SimeonFamily,
            BlipSprite.Lester,
            BlipSprite.Lamar,
            BlipSprite.Michael,
            BlipSprite.Michael2,
            BlipSprite.Franklin,
            BlipSprite.Franklin2,
            BlipSprite.Franklin3,
            BlipSprite.FranklinC,
            BlipSprite.Trevor,
            BlipSprite.Trevor2,
            BlipSprite.Trevor3,
            BlipSprite.Chinese,
            BlipSprite.Solomon,
            BlipSprite.MartinMadrazo,
            BlipSprite.Devin,
            BlipSprite.DevinDollarSign2,
            BlipSprite.Exile,
            BlipSprite.Exile2,
            BlipSprite.FIB,
            BlipSprite.TheJewelStoreJob,
            BlipSprite.ThePortOfLSHeist,
            BlipSprite.TheBureauRaid,
            BlipSprite.TheBigScore,
            BlipSprite.TheSharmootaJob,
            BlipSprite.ThePaletoScore,
            BlipSprite.BiolabHeist,
            BlipSprite.HeistSetup,
        };

        public static IEnumerable<BlipSprite> Todos => Icones;

        public static bool Eh(BlipSprite icone) => Icones.Contains(icone);
    }
}

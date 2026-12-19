using System;
using System.Reflection;
using GTA.UI;

namespace GtaAcessivel
{
    /// <summary>
    /// A legenda e a caixa de ajuda que estão na tela. O mod compila com o SHVDN
    /// 3.6.0, e essas leituras só existem nas versões 3.7.0-nightly: por isso são
    /// procuradas pelo nome, uma vez só.
    /// </summary>
    internal static class TextosNaTela
    {
        private static readonly Func<string> LerLegenda = Procurar("SubtitleMessage");
        private static readonly Func<string> LerAjuda = Procurar("HelpTextMessage");

        public static bool DaPraLer => LerLegenda != null && LerAjuda != null;

        /// <summary>Com os códigos de cor do jogo. Só com DaPraLer.</summary>
        public static string Legenda => LerLegenda();

        /// <summary>Pode ser a de antes, se não há caixa na tela agora. Só com DaPraLer.</summary>
        public static string Ajuda => LerAjuda();

        private static Func<string> Procurar(string propriedade)
        {
            MethodInfo ler = typeof(Screen).GetProperty(propriedade, BindingFlags.Public | BindingFlags.Static)?.GetMethod;
            return ler == null || ler.ReturnType != typeof(string)
                ? null
                : (Func<string>)Delegate.CreateDelegate(typeof(Func<string>), ler);
        }
    }
}

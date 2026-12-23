using System;
using System.IO;

namespace GtaAcessivel
{
    /// <summary>
    /// Os caminhos do mod no simulador. Igual ao GTA/Core/Caminhos.cs, menos a pasta do
    /// jogo e a de configuração: aqui elas ficam dentro da pasta do simulador (bin), pra que rodar os
    /// testes nunca leia nem apague a configuração e o log de quem joga de verdade.
    /// </summary>
    public static class Caminhos
    {
        public static string PastaScripts { get; } = AppContext.BaseDirectory;

        // A do simulador mesmo: o atualizador lista e apaga os ".antigo" dela, então tem que existir e não ser a do jogo.
        public static string PastaDoJogo => PastaScripts;

        public static string PastaDoMod => Path.Combine(PastaScripts, "GtaAcessivel");

        public static string PastaDeIdiomas => Path.Combine(PastaDoMod, "lang");

        public static string PastaDeConfiguracao => Path.Combine(PastaScripts, "ModSettings-simulador");

        public static string ArquivoDeConfiguracao => Path.Combine(PastaDeConfiguracao, "gtaAcessivel.json");

        public static string ArquivoDeLog => Path.Combine(PastaDeConfiguracao, "gtaAcessivel.log");

        public static string ArquivoDoDiarioDoPiloto => Path.Combine(PastaDeConfiguracao, "gtaAcessivel-piloto.log");

        public static string ArquivoDaGravacaoDeDirecao => Path.Combine(PastaDeConfiguracao, "gtaAcessivel-direcao.csv");

        public static string ArquivoMarcaOnline => Path.Combine(PastaDeConfiguracao, "gtaAcessivel-online.txt");
    }
}

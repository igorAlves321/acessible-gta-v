using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Descobre em que número do perfil o jogo grava cada opção. Nenhuma fonte
    /// pública diz onde ficam a rádio, o salvamento, o Rockstar Editor e outras,
    /// então o mod anota o perfil inteiro ao abrir o menu e, depois que o jogo
    /// grava, escreve no log os números que mudaram. Mudando uma opção de cada
    /// vez, o log mostra o número dela e o que cada valor quer dizer.
    /// </summary>
    internal sealed class MudancasNoPerfil
    {
        // A lista pública do FiveM vai até 800, e o jogo usa pelo menos até 806.
        // A folga cobre números que ninguém anotou ainda.
        private const int MaiorNumero = 1023;

        private readonly int[] _aoAbrir = new int[MaiorNumero + 1];
        private bool _anotado;

        /// <summary>Uma vez ao abrir o menu, nunca por frame.</summary>
        public void AnotarAoAbrir()
        {
            for (int numero = 0; numero <= MaiorNumero; numero++)
                _aoAbrir[numero] = Game.GetProfileSetting(numero);

            _anotado = true;
        }

        /// <summary>Depois que o jogo gravou: cada número que mudou, com o valor de antes e o de agora.</summary>
        public List<string> Comparar()
        {
            var mudancas = new List<string>();
            if (!_anotado)
                return mudancas;

            _anotado = false;
            for (int numero = 0; numero <= MaiorNumero; numero++)
            {
                int agora = Game.GetProfileSetting(numero);
                if (agora != _aoAbrir[numero])
                    mudancas.Add(numero + ": " + _aoAbrir[numero] + " para " + agora);
            }

            return mudancas;
        }
    }
}

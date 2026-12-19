using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// As telas de aviso do jogo ("tem certeza?"), que cobrem tudo e esperam uma
    /// resposta. Sem ler, o jogador fica preso sem saber por quê.
    /// </summary>
    internal sealed class AvisoDoJogo
    {
        private const string ComoResponder = "Enter aceita, Esc volta. Se houver a opção não, é Espaço.";

        private int _falado;

        public static bool NaTela => Function.Call<bool>(Hash.IS_WARNING_MESSAGE_ACTIVE);

        /// <summary>O texto de um aviso que acabou de aparecer, ou null.</summary>
        public string Atualizar()
        {
            int aviso = NaTela ? Function.Call<int>(Hash.GET_WARNING_SCREEN_MESSAGE_HASH) : 0;
            if (aviso == _falado)
                return null;

            _falado = aviso;
            if (aviso == 0)
                return null;

            string texto = TextoDoJogo.DoHash(aviso) ?? Texto.De("não consegui ler o texto.");
            return Texto.De("Aviso do jogo: {0}", texto) + " " + Texto.De(ComoResponder);
        }
    }
}

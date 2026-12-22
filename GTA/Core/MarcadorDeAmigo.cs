using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Diz se um marcador é de um amigo. O jogo pinta de azul no mapa quem a missão pôs do
    /// lado do jogador (o Trevor e o Brad no Prólogo), mas a cor guardada no marcador
    /// continua sendo a vermelha: só pela cor, o amigo passaria por alvo.
    /// </summary>
    public static class MarcadorDeAmigo
    {
        // HUD_COLOUR_BLUE, a cor de amigo no mapa.
        private const int AzulNaTela = 9;

        public static bool Eh(Blip marcador)
        {
            Ped eu = Game.Player.Character;
            return marcador.Entity is Ped pessoa && pessoa.Exists() && EhAmigo(pessoa, eu)
                || CorNaTela(marcador) == AzulNaTela;
        }

        /// <summary>A cor com que o jogo desenha o marcador, no número dele de cores da tela.</summary>
        public static int CorNaTela(Blip marcador) => Function.Call<int>(Hash.GET_BLIP_HUD_COLOUR, marcador.Handle);

        /// <summary>É do grupo do jogador, ou o jogo diz que gosta dele.</summary>
        public static bool EhAmigo(Ped pessoa, Ped eu) =>
            pessoa.RelationshipGroup == eu.RelationshipGroup
            || Pessoas.EhCompanheiro(pessoa, eu, Pessoas.GrupoDoJogador());
    }
}

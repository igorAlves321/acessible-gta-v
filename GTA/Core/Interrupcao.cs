using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quando algo que o mod mudou no jogo tem que ser desfeito: morte,
    /// prisão, troca de personagem, cena ou missão.
    /// Uso: Comecar() ao ligar o recurso e Motivo() no tick.
    /// </summary>
    public sealed class Interrupcao
    {
        private int _personagem;

        /// <summary>Guarda quem é o personagem de agora, pra perceber a troca.</summary>
        public void Comecar() => _personagem = Game.Player.Character.Handle;

        /// <summary>O que aconteceu, pronto pro fim de uma frase ("você morreu"), ou null se nada mudou.</summary>
        public string Motivo()
        {
            if (Game.IsLoading)
                return "o jogo está carregando";
            if (Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
                return "o personagem está sendo trocado";
            if (Game.Player.IsDead)
                return "você morreu";
            if (Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true))
                return "você foi preso";
            if (Game.Player.Character.Handle != _personagem)
                return "o personagem mudou";
            if (Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING))
                return "começou uma cena";
            return Game.IsMissionActive ? "começou uma missão" : null;
        }
    }
}

using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Deixa o tempo do jogo quase parado enquanto o menu está aberto, perto do
    /// que o pause de verdade faz, só que sem congelar os scripts. Assim ninguém
    /// ataca o jogador nem o carro anda sozinho enquanto ele mexe nas configurações.
    /// </summary>
    internal sealed class MundoParado
    {
        // O jogo não aceita escala zero: ele põe a menor que tem, e o mundo anda bem devagar.
        private const float Parado = 0f;

        private readonly EscalaDoTempo _tempo = new EscalaDoTempo();

        /// <summary>Chame a cada tick com o menu aberto: se uma cena começar, o tempo volta.</summary>
        public void Parar()
        {
            if (NoMeioDeUmaCena())
                Soltar();
            else
                _tempo.Mudar(Parado);
        }

        public void Soltar() => _tempo.Devolver();

        // Cena e troca de personagem têm tempo próprio, e o jogo se perde se ele parar.
        private static bool NoMeioDeUmaCena() =>
            Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
    }
}

using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Um minigame que aparece numa missão da história: o nome dele, a explicação
    /// falada e o script da missão em que ele aparece. O jogo não diz quando o
    /// minigame começa, só que a missão está rodando, então o mod fala da missão.
    /// </summary>
    internal sealed class MinigameDaHistoria
    {
        private readonly int[] _hashesDosScripts;

        /// <param name="nome">Em português; traduzido na hora de falar.</param>
        /// <param name="explicacao">Em português; traduzida na hora de falar.</param>
        /// <param name="scripts">Nome do script da missão, como no missions.xml do jogo.</param>
        public MinigameDaHistoria(string nome, string explicacao, params string[] scripts)
        {
            Nome = nome;
            Explicacao = explicacao;
            _hashesDosScripts = scripts.Select(Game.GenerateHash).ToArray();
        }

        public string Nome { get; }

        public string Explicacao { get; }

        /// <summary>A missão do minigame está rodando agora.</summary>
        public bool MissaoRodando => _hashesDosScripts.Any(ScriptRodando);

        private static bool ScriptRodando(int hash) =>
            // O jogo devolve o número de cópias rodando menos um: acima de zero, está rodando.
            Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, hash) > 0;
    }
}

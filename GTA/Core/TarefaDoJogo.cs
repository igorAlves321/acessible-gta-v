using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Confere se uma tarefa dada a uma pessoa ainda está com ela.</summary>
    public static class TarefaDoJogo
    {
        // Estados que o jogo devolve: 0 vai começar, 1 fazendo, 2 em espera.
        // Daí em diante, a tarefa acabou ou nunca existiu.
        private const int UltimoEstadoAtivo = 2;

        /// <param name="nome">Nome da tarefa nos scripts do jogo ("SCRIPT_TASK_...").</param>
        public static bool EstaAtiva(Ped pessoa, string nome)
        {
            int estado = Function.Call<int>(Hash.GET_SCRIPT_TASK_STATUS, pessoa, Game.GenerateHash(nome));
            return estado >= 0 && estado <= UltimoEstadoAtivo;
        }
    }
}

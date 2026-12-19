using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Fala quando o jogador entra ou sai de lugar fechado e de escada de mão.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoLugarMs = 150;
        private const int DuracaoDeLugarNovoMs = 800;
        private const int DuracaoNaEscadaMs = 300;

        /// <summary>Número da tarefa de subir escada de mão (CTaskClimbLadder) no jogo.</summary>
        private const int TarefaDeEscadaDeMao = 1;

        private readonly Intervalo _checagemDeLugar = new Intervalo(IntervaloDoLugarMs);
        private readonly MudancaEstavel _lugarFechado = new MudancaEstavel(DuracaoDeLugarNovoMs);
        private readonly MudancaEstavel _escadaDeMao = new MudancaEstavel(DuracaoNaEscadaMs);

        private void TickAvisoDeLugar()
        {
            int agora = Game.GameTime;
            if (!_checagemDeLugar.Passou(agora))
                return;

            // A leitura continua com o aviso desligado, pra ele voltar sabendo onde o jogador está.
            Ped eu = Game.Player.Character;
            bool fechado = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, eu) != 0;
            if (_lugarFechado.Mudou(fechado, agora) && _config.Arredores.AvisarLugarFechado)
                Fala.Pedir(fechado ? "Entrou em lugar fechado." : "Saiu do lugar fechado.");

            bool naEscada = NaEscadaDeMao(eu);
            if (_escadaDeMao.Mudou(naEscada, agora) && _config.Arredores.AvisarEscadaDeMao)
                Fala.Pedir(naEscada ? "Na escada de mão." : "Saiu da escada de mão.");
        }

        private static bool NaEscadaDeMao(Ped pessoa)
        {
            return Function.Call<bool>(Hash.GET_IS_TASK_ACTIVE, pessoa, TarefaDeEscadaDeMao);
        }
    }
}

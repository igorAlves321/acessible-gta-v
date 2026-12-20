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
        private readonly MudancaEstavel<bool> _lugarFechado = new MudancaEstavel<bool>(DuracaoDeLugarNovoMs);
        private readonly MudancaEstavel<bool> _escadaDeMao = new MudancaEstavel<bool>(DuracaoNaEscadaMs);

        private void TickAvisoDeLugar()
        {
            int agora = Game.GameTime;
            if (!_checagemDeLugar.Passou(agora))
                return;

            // A leitura continua com o aviso desligado, pra ele voltar sabendo onde o jogador está.
            Ped eu = Game.Player.Character;
            bool fechado = Corpo.EmInterior(eu);
            if (_lugarFechado.Mudou(fechado, agora) && _config.Arredores.AvisarLugarFechado)
                Fala.Pedir(fechado ? Texto.De("Entrou em lugar fechado.") : Texto.De("Saiu do lugar fechado."));

            bool naEscada = NaEscadaDeMao(eu);
            if (_escadaDeMao.Mudou(naEscada, agora) && _config.Arredores.AvisarEscadaDeMao)
                Fala.Pedir(naEscada ? Texto.De("Na escada de mão.") : Texto.De("Saiu da escada de mão."));
        }

        private static bool NaEscadaDeMao(Ped pessoa)
        {
            return Function.Call<bool>(Hash.GET_IS_TASK_ACTIVE, pessoa, TarefaDeEscadaDeMao);
        }
    }
}

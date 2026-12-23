using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A missão que manda se proteger às vezes tira o controle do jogador e espera, e a ordem
    /// de proteção que o mod deu continua valendo por cima da dela: as duas se esperam e nada
    /// mais acontece. Quando isso dura, o mod retira a ordem dele e encosta pelo botão, que a missão aceita.
    /// Só quando era mesmo pra se proteger: a missão também tira o controle num ponto amarelo por outros
    /// motivos (abrir uma garagem), e mexer no personagem ali trava ela.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Mais que uma troca de câmera da missão, e pouco pra quem está esperando sem saber.</summary>
        private const int ProtecaoTravadaMs = 6000;

        private const string TarefaDeProteger = "SCRIPT_TASK_PUT_PED_DIRECTLY_INTO_COVER";

        private readonly Persistencia _protecaoTravada = new Persistencia();

        private void TickDestravarProtecao()
        {
            if (!_protecaoTravada.Durou(MissaoParouNaProtecao(), Game.GameTime, ProtecaoTravadaMs))
                return;

            _protecaoTravada.Zerar();
            Ped eu = Game.Player.Character;
            Log.Info($"Proteção travada: {EstadoDaProtecao(eu)}.");
            _motivoDaProtecao = MotivoDaProtecao.Pedido;
            IrProPasso(PassoDaProtecao.PeloBotao, PassoDaProtecao.Nenhum);
        }

        private bool MissaoParouNaProtecao()
        {
            if (!Game.IsMissionActive || Game.Player.CanControlCharacter
                || Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
                return false;

            Ped eu = Game.Player.Character;
            return !eu.IsDead && !eu.IsInVehicle() && EraPraProteger(eu) && PertoDoPontoDeProtecao();
        }

        /// <summary>A missão pediu, ou a ordem do mod ainda está valendo (recarregar o mod apaga o pedido, mas não a ordem).</summary>
        private bool EraPraProteger(Ped eu) =>
            _missaoPedeProtecao || TarefaDoJogo.EstaAtiva(eu, TarefaDeProteger);

        private string EstadoDaProtecao(Ped eu)
        {
            Blip ponto = PontoDeProtecao();
            float distancia = ponto == null ? -1f : Geometria.Distancia2D(eu.Position, ponto.Position);
            return $"protegido={eu.IsInCover}, ordem do mod ativa={TarefaDoJogo.EstaAtiva(eu, TarefaDeProteger)}, "
                + $"virado pra esquerda={Function.Call<bool>(Hash.IS_PED_IN_COVER_FACING_LEFT, eu)}, "
                + $"ponto a {distancia:0.00} m, rumo={eu.Heading:0}, posição={eu.Position}";
        }
    }
}

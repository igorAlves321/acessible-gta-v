using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O carro ficou preso e nenhuma ré resolveu, como atravessado na porta de uma garagem.
    /// Quem enxerga manobra aos poucos; aqui o mod põe o carro na rua mais perto e segue a
    /// viagem. Em missão não: sumir com o carro pode falhar ela, e quem decide é o jogador.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Preso de novo logo depois, levar outra vez só repetiria o problema.</summary>
        private const int EntreResgatesMs = 60000;

        private int? _tirouOCarroEm;

        /// <summary>True se o carro foi pra rua e o piloto continua dali.</summary>
        private bool TirouOCarroPreso(FimDoPiloto fim)
        {
            bool viajando = _jeitoDoPiloto is PilotoDeCarro || _jeitoDoPiloto is PilotoDeFuga;
            if (!fim.CarroPreso || !viajando || !PodeTirarOCarroPreso())
                return false;

            if (!CarroPraRua.Tentar(Veiculos.AtualDe(_jeitoDoPiloto.Jogador), out string onde))
            {
                Log.Info("Piloto: não deu pra tirar o carro preso. " + onde);
                return false;
            }

            _tirouOCarroEm = Game.GameTime;
            PararPilotoCalado();
            ZerarAssistente();
            Fala.Pedir(Texto.De("Carro preso. Levei pra rua.") + " " + onde, PrioridadeDaFala.Critica);
            LigarPiloto();
            return true;
        }

        private bool PodeTirarOCarroPreso()
        {
            bool haPouco = _tirouOCarroEm != null && Game.GameTime - _tirouOCarroEm.Value < EntreResgatesMs;
            return _config.Direcao.PilotoTiraCarroPreso && !Game.IsMissionActive && !haPouco
                && CarroPraRua.MotivoPraNaoLevar(Game.Player.Character) == null;
        }
    }
}

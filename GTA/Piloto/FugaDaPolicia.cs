using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Quando o piloto foge da polícia, e o que vem depois. Com o piloto de carro ligado, a
    /// fuga toma o lugar da viagem assim que aparecem estrelas, e a viagem volta quando elas
    /// somem. Com ele desligado, o mod só avisa que dá pra fugir.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly Intervalo _vezDaDicaDeFuga = new Intervalo(1000);
        private bool _deuDicaDeFuga;

        private const int CertezaDeFugirMs = 1500;
        private readonly Persistencia _deveFugirMesmo = new Persistencia();

        /// <summary>O objetivo escrito da missão manda despistar a polícia.</summary>
        private bool _objetivoDeDespistar;

        /// <summary>
        /// Quem decide é o DecisorDoPiloto: em missão, as estrelas podem fazer parte dela, e
        /// ir pro objetivo é o certo; a ficha da missão pode mudar isso.
        /// </summary>
        private bool DeveFugirDaPolicia()
        {
            if (Game.Player.WantedLevel <= 0)
                return false;
            ModoDoPiloto modo = DecisorDoPiloto.Decidir(LerRetratoDoJogo(), _config.Direcao.FugirDaPolicia).Modo;
            return NomeDoModo.JeitoQueFaz(modo) == ModoDoPiloto.FugirDaPolicia;
        }

        /// <summary>A viagem de carro virou fuga. Seguindo alguém, não: perder o alvo falha a missão.</summary>
        private bool TrocouAViagemPelaFuga()
        {
            // Entre um objetivo e outro a missão fica um instante sem destino: isso não é motivo pra fugir.
            bool deve = _jeitoDoPiloto is PilotoDeCarro && DeveFugirDaPolicia();
            if (!_deveFugirMesmo.Durou(deve, Game.GameTime, CertezaDeFugirMs))
                return false;

            Ped jogador = _jeitoDoPiloto.Jogador;
            LigarPilotoCom(new PilotoDeFuga(DeveFugirDaPolicia, interrompeuViagem: true), jogador, jogador.CurrentVehicle);
            return true;
        }

        /// <summary>A fuga acabou: volta pra viagem, se tinha uma, ou devolve o carro ao jogador.</summary>
        private void DepoisDaFuga(PilotoDeFuga fuga)
        {
            if (fuga.FicouPreso)
                return;

            if (fuga.InterrompeuViagem || LerDestino() != null)
                LigarPiloto();
            else
                Fala.Pedir(Texto.De("Você está no controle."), PrioridadeDaFala.Critica);
        }

        private void TickDicaDeFuga()
        {
            if (!_vezDaDicaDeFuga.Passou(Game.GameTime))
                return;

            if (Game.Player.WantedLevel <= 0)
            {
                _deuDicaDeFuga = false;
                return;
            }

            Ped eu = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            bool dirigindo = veiculo != null && veiculo.Driver == eu && Veiculos.EhDeRua(veiculo);
            if (_deuDicaDeFuga || _pilotoLigado || !dirigindo || MomentoDoJogo.JogoNoControle || !DeveFugirDaPolicia())
                return;

            _deuDicaDeFuga = true;
            Fala.Pedir(Texto.De("Ligue o piloto automático pra fugir da polícia."));
        }
    }
}

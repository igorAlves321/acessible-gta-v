using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Se protege sem o jogador pedir: quando o objetivo manda se proteger, ou quando ele está
    /// parado no ponto amarelo, a missão não anda e o texto do objetivo se perdeu (recarregar
    /// o mod apaga ele). Só com o jogador parado, e mexer pra andar devolve o controle.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDeProtegerSozinhoMs = 250;

        /// <summary>Dá tempo de ouvir o objetivo, e de quem quer ir por conta própria começar a andar.</summary>
        private const int ParadoComOrdemMs = 2500;

        /// <summary>Sem ordem é palpite: espera mais, que quase todo ponto some logo que o jogador pisa nele.</summary>
        private const int ParadoNoPontoMs = 5000;

        private const int TentativasPorObjetivo = 3;

        private readonly Intervalo _verSeProtege = new Intervalo(IntervaloDeProtegerSozinhoMs);
        private readonly Persistencia _paradoComOrdem = new Persistencia();
        private readonly Persistencia _paradoNoPonto = new Persistencia();

        /// <summary>O objetivo escrito manda se proteger. A caixa de ajuda não conta: ela também ensina no meio de um tiroteio.</summary>
        private bool _objetivoEhProteger;

        private int _tentativasDeProteger;
        /// <summary>O ponto em que já tentou sem ordem: um palpite por ponto.</summary>
        private int? _pontoDoPalpite;

        private void AnotarOrdemDeProteger(string cru)
        {
            _objetivoEhProteger = _missaoPedeProtecao = TextoCruDoJogo.MandaProteger(cru);
            _tentativasDeProteger = 0;
        }

        private void EsquecerOrdemDeProteger()
        {
            _objetivoEhProteger = _missaoPedeProtecao = false;
            _tentativasDeProteger = 0;
            _pontoDoPalpite = null;
        }

        private void TickProtegerSozinho()
        {
            if (!_verSeProtege.Passou(Relogio.Agora))
                return;

            Blip ponto = PodeProtegerSozinho() ? PontoDeProtecao() : null;
            bool comOrdem = ponto != null && _objetivoEhProteger && _tentativasDeProteger < TentativasPorObjetivo;
            if (_paradoComOrdem.Durou(comOrdem, Relogio.Agora, ParadoComOrdemMs))
            {
                _paradoComOrdem.Zerar();
                _tentativasDeProteger++;
                Log.Info("Proteção: o objetivo manda, vou sozinho.");
                SeProteger();
                return;
            }

            bool semTexto = ponto != null && !_objetivoEhProteger && _textoDoObjetivo == null
                && Legendas.Ler && Legendas.LerObjetivos
                && ponto.Handle != _pontoDoPalpite && PertoDoPontoDeProtecao();
            if (!_paradoNoPonto.Durou(semTexto, Relogio.Agora, ParadoNoPontoMs))
                return;

            _paradoNoPonto.Zerar();
            _pontoDoPalpite = ponto.Handle;
            Log.Info("Proteção: parado no ponto e a missão não anda, tentando encostar.");
            Encostar(MotivoDaProtecao.Palpite);
        }

        /// <summary>A pé, em missão, parado, sem mirar e com o jogo rodando.</summary>
        private bool PodeProtegerSozinho()
        {
            if (!_config.Combate.ProtegerSozinho || !Game.IsMissionActive || _pilotoLigado
                || _passoDaProtecao != PassoDaProtecao.Nenhum
                || MenuDePausaAberto || Game.IsLoading || Game.IsPaused || MomentoDoJogo.JogoNoControle)
                return false;

            Ped eu = Game.Player.Character;
            return !eu.IsDead && !eu.IsInCover && !eu.IsGoingIntoCover
                && !eu.IsInVehicle() && !eu.IsSwimming && !Corpo.NoAr(eu)
                && !Game.IsControlPressed(Control.Aim) && !ControlesDoJogador.MexeuPraAndar();
        }
    }
}

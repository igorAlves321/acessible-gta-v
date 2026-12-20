using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Paraquedas: avisa a hora de abrir e, pela tecla de manobra, guia o pouso
    /// até o alvo (PousoGuiadoDeParaquedas).
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoParaquedasMs = 500;

        private readonly PousoGuiadoDeParaquedas _pousoGuiado = new PousoGuiadoDeParaquedas();
        private readonly Intervalo _checagemDoParaquedas = new Intervalo(IntervaloDoParaquedasMs);
        private bool _avisouPraAbrir;

        private void ConferirParaquedas()
        {
            if (!_checagemDoParaquedas.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            if (!eu.Exists())
                return;

            if (_pousoGuiado.Ativo)
            {
                string aviso = _pousoGuiado.Conferir();
                if (aviso != null)
                    Fala.Pedir(aviso, PrioridadeDaFala.Critica);
                return;
            }

            AvisarPraAbrirOParaquedas(eu);
        }

        private void AvisarPraAbrirOParaquedas(Ped eu)
        {
            if (!eu.IsInParachuteFreeFall)
            {
                _avisouPraAbrir = false;
                return;
            }

            if (_avisouPraAbrir || !Precisao.AvisarPraAbrirOParaquedas || eu.HeightAboveGround > Precisao.AlturaPraAbrirOParaquedas)
                return;

            _avisouPraAbrir = true;
            string tecla = TeclaDoJogo.TentarDoJogador(Control.ParachuteDeploy, out string nome) ? " " + nome + "." : "";
            Fala.Pedir(Texto.De("Abra o paraquedas agora.") + tecla, PrioridadeDaFala.Critica);
        }

        /// <summary>Caindo de paraquedas: liga ou desliga o pouso guiado até o alvo.</summary>
        private void AlternarPousoGuiado()
        {
            if (_pousoGuiado.Ativo)
            {
                _pousoGuiado.Cancelar();
                Fala.Pedir(Texto.De("Pouso guiado desligado. O paraquedas é seu."));
                return;
            }

            Ped eu = Game.Player.Character;
            if (Veiculos.AtualDe(eu) != null || !AlturaDeVoo.DeParaquedas(eu))
            {
                Fala.Pedir(Texto.De("Só dá pra guiar o pouso caindo de paraquedas."));
                return;
            }

            AlvoDePrecisao alvo = LerAlvoDePrecisao();
            if (alvo == null || !alvo.Existe)
            {
                Fala.Pedir(Texto.De("Marque um waypoint ou siga um marcador pra pousar nele."));
                return;
            }

            _avisouPraAbrir = true;
            _pousoGuiado.Comecar(eu, alvo, Precisao.AlturaPraAbrirOParaquedas);
            Fala.Pedir(Texto.De("Pouso guiado até {0}. {1}.", alvo.Nome, DescreverRumo(alvo.Posicao)));
        }

        /// <summary>Falha no pouso guiado: devolve o paraquedas ao jogador.</summary>
        private void LargarPousoGuiado()
        {
            if (_pousoGuiado.Ativo)
                _pousoGuiado.Cancelar();
        }

        private string SituacaoDoParaquedas()
        {
            Ped eu = Game.Player.Character;
            if (Veiculos.AtualDe(eu) != null || !AlturaDeVoo.DeParaquedas(eu))
                return null;

            string estado = eu.IsInParachuteFreeFall ? Texto.De("paraquedas fechado") : Texto.De("paraquedas aberto");
            return _pousoGuiado.Ativo ? estado + ", " + Texto.De("pouso guiado ligado") : estado;
        }
    }
}

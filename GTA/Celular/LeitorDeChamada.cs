using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// A parte do leitor de celular que cuida da chamada: quem liga, pra quem, e
    /// as opções que o contato dá (os serviços de emergência, ou sim e não).
    /// Seta pra cima ou pra baixo repete uma pergunta de sim ou não.
    /// </summary>
    public partial class ModPrincipal
    {
        private SituacaoDaChamada _chamada;

        /// <summary>Na chamada, só a pergunta dos serviços tem linhas pra andar.</summary>
        private bool ChamadaSemLista =>
            _chamada != SituacaoDaChamada.SemChamada && _chamada != SituacaoDaChamada.EscolhendoServico;

        private void AtualizarChamada(int agora, bool podeFalar)
        {
            SituacaoDaChamada situacao = MemoriaDoCelular.VersaoConhecidaDoJogo
                ? ChamadaDoCelular.Situacao
                : SituacaoDaChamada.SemChamada;

            if (situacao != _chamada)
            {
                _chamada = situacao;

                // O número da linha de agora ainda é o da tela de antes.
                EsquecerLinhaDoCelular();
                _ignorarLinhaAte = agora + EsperaDepoisDeTrocarDeTelaMs;
                _introducaoDaLinha = situacao == SituacaoDaChamada.EscolhendoServico
                    ? ChamadaDoCelular.PerguntaDosServicos
                    : null;
                if (!DentroDaLinha())
                    _textoAberto = false;

                if (podeFalar)
                    Fala.Pedir(TextoDaChamada());
            }
            else if (podeFalar && EsperaTecla(situacao) && ApertouSetaNoCelular())
            {
                Fala.ResponderTecla(() => Fala.Pedir(TextoDaChamada()));
            }
        }

        private static bool EsperaTecla(SituacaoDaChamada situacao) =>
            situacao == SituacaoDaChamada.SimOuNao || situacao == SituacaoDaChamada.Recebendo;

        private static bool ApertouSetaNoCelular() =>
            ApertouNoCelular(Control.PhoneUp) || ApertouNoCelular(Control.PhoneDown);

        /// <summary>O que falar na situação de agora, ou null se não tem nada. Os serviços saem com a linha focada.</summary>
        private string TextoDaChamada()
        {
            switch (_chamada)
            {
                case SituacaoDaChamada.Ligando:
                    return ChamadaDoCelular.TextoDeLigando();
                case SituacaoDaChamada.Recebendo:
                    return ChamadaDoCelular.TextoDeQuemLiga();
                case SituacaoDaChamada.SimOuNao:
                    return ChamadaDoCelular.TextoDoSimOuNao();
                default:
                    return null;
            }
        }
    }
}

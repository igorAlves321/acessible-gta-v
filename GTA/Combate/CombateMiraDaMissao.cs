using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// A mira presa em missão: vale mesmo com "Prender a mira no inimigo" desligado, vai
    /// primeiro em quem a missão marcou de vermelho e, sem pessoa pra mirar, no veículo ou
    /// objeto marcado, sem trocar o alvo da mira. Se nada aparece, diz onde o alvo está.
    /// </summary>
    public partial class ModPrincipal
    {
        // Tempo pra mira pegar uma pessoa antes de ir pro veículo ou objeto da missão.
        private const int EsperaPelaPessoaMs = 400;

        private const int EsperaPraDizerOndeEstaOAlvoMs = 1200;
        private const int EntreAvisosDeOndeEstaOAlvoMs = 8000;

        private readonly Intervalo _varreduraDaMissao = new Intervalo(IntervaloDaVarreduraDaMiraMs);
        private List<CoisaNaMira> _coisasDaMissao = new List<CoisaNaMira>();
        private readonly Persistencia _miraSemAlvo = new Persistencia();
        private int _disseOndeEstaOAlvoEm = -EntreAvisosDeOndeEstaOAlvoMs;

        private bool TravaNaMissao => _config.Combate.TravarNoAlvoDaMissao && Game.IsMissionActive;

        private bool MiraPresaVale => _config.Combate.PrenderMira || TravaNaMissao;

        /// <summary>
        /// Quem a mira pega antes dos outros: o inimigo marcado, e o alvo marcado que está
        /// fugindo. Marcado parado que não é inimigo fica pra trás: pode ser um refém.
        /// </summary>
        private bool VemPrimeiroNaMira(Ped pessoa) =>
            TravaNaMissao && DetectorDeMarcadasDeVermelho.MarcadaDeVermelho(pessoa);

        /// <summary>Sem pessoa presa, prende no veículo ou objeto da missão. True se a mira está nele.</summary>
        private bool SegurouCoisaDaMissao()
        {
            int agora = Game.GameTime;
            if (!TravaNaMissao || _miraPresa.Alvo != null || TempoMirando(agora) < EsperaPelaPessoaMs)
            {
                _miraEmCoisa.Soltar();
                return false;
            }

            if (_varreduraDaMissao.Passou(agora))
            {
                _coisasDaMissao = DetectorDeCoisasDaMissao.Procurar(
                    Game.Player.Character, RaioDosVeiculosDaMira, RaioDosObjetosDaMira);
            }

            if (_coisasDaMissao.Count == 0 && _miraEmCoisa.Alvo == null)
                return false;

            AtualizarMiraEmCoisa(_coisasDaMissao);
            if (_miraEmCoisa.Alvo == null)
                return false;

            _miraSemAlvo.Zerar();
            return true;
        }

        /// <summary>Mirando sem pegar nada: o alvo está atrás do jogador ou de uma parede, e o silêncio não diz isso.</summary>
        private void DizerOndeEstaOAlvoDaMissao(int agora)
        {
            bool semAlvo = TravaNaMissao && _miraPresa.Alvo == null;
            if (!_miraSemAlvo.Durou(semAlvo, agora, EsperaPraDizerOndeEstaOAlvoMs)
                || TempoMirando(agora) < EsperaPraDizerOndeEstaOAlvoMs
                || agora - _disseOndeEstaOAlvoEm < EntreAvisosDeOndeEstaOAlvoMs)
                return;

            _disseOndeEstaOAlvoEm = agora;
            // Um ponto do mapa sem nada em cima não é coisa de mirar.
            List<Blip> alvos = MarcadoresDaCor(CorDoObjetivo.Vermelho).FindAll(alvo => alvo.Entity != null);
            if (alvos.Count > 0)
                Fala.Pedir(Texto.De("Alvo fora da mira.") + " " + DescreverAlvos(alvos, CorDoObjetivo.Vermelho));
        }
    }
}

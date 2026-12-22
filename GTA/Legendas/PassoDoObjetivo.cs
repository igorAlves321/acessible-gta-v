using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O que fazer com o alvo do objetivo, além de onde ele fica: a tecla de mirar e
    /// atirar no que está de vermelho, como pegar o que está de verde, e o bipe que leva
    /// até o resto. Quando o alvo some (o dinheiro foi pego), passa pro próximo da mesma cor.
    /// </summary>
    public partial class ModPrincipal
    {
        // Quem já ouviu a tecla de atirar algumas vezes não precisa dela em todo tiroteio.
        private const int VezesQueEnsinaAMirar = 3;

        private int _ensinouAMirar;

        /// <summary>O bipe foi ligado pelo objetivo, e não pelo jogador: o objetivo novo pode mudar ele.</summary>
        private bool _bipeEhDoObjetivo;

        /// <summary>A dica do alvo mais perto, já com um espaço na frente, ou vazio.</summary>
        private string ComoAgirNoAlvo(Blip alvo, CorDoObjetivo cor)
        {
            Ped eu = Game.Player.Character;
            if (eu.IsInVehicle())
                return "";
            if (cor == CorDoObjetivo.Vermelho)
                return ComoMirar(eu, alvo);

            bool daPraPegar = cor == CorDoObjetivo.Verde && !(alvo.Entity is Ped) && !(alvo.Entity is Vehicle);
            return daPraPegar ? " " + Texto.De("Pra pegar, chegue em cima.") : "";
        }

        /// <summary>Marcado que não é inimigo pode ser um refém pra só mirar: aí a tecla de atirar não é dita.</summary>
        private string ComoMirar(Ped eu, Blip alvo)
        {
            if (_ensinouAMirar >= VezesQueEnsinaAMirar || !MiraPresaVale || !Armas.EhDeFogo(eu.Weapons.Current)
                || !ControlesDoJogador.NoTecladoEMouse()
                || !TeclaDoJogo.TentarDoJogador(Control.Aim, out string mirar))
                return "";

            _ensinouAMirar++;
            string dica = " " + Texto.De("Pra mirar, segure {0}. A mira trava sozinha.", mirar);
            bool soMirar = alvo.Entity is Ped pessoa && !InimigosVivos().Contains(pessoa);
            return soMirar || !TeclaDoJogo.TentarDoJogador(Control.Attack, out string atirar)
                ? dica
                : dica + " " + Texto.De("Pra atirar, {0}.", atirar);
        }

        /// <summary>Liga o bipe até o alvo, se o jogador não está seguindo outra coisa. No que é pra atirar, quem guia é a mira.</summary>
        private void BiparAteOObjetivo(Blip alvo, CorDoObjetivo cor)
        {
            bool jogadorEscolheuOutro = EstaSeguindoAlvo && !_bipeEhDoObjetivo;
            if (!Legendas.BipeAteOObjetivo || !Game.IsMissionActive || jogadorEscolheuOutro)
                return;

            if (cor == CorDoObjetivo.Vermelho)
            {
                PararDeSeguir();
                return;
            }

            SeguirMarcador(alvo, NomeDoMarcador(alvo));
            _bipeEhDoObjetivo = true;
        }

        /// <summary>O alvo que o bipe seguia sumiu: se a missão tem outro da mesma cor, diz onde ele fica.</summary>
        private void ProcurarProximoDoObjetivo()
        {
            if (!Game.IsMissionActive || _corDoObjetivo == CorDoObjetivo.Nenhuma || _rumoDoObjetivoPendente)
                return;

            _rumoDoObjetivoPendente = true;
            _rumoDoObjetivoDesde = Relogio.Agora;
            _rumoDoObjetivoEm = Relogio.Agora + EsperaPeloMarcadorMs;
            _tentativasDoRumo = TentativasPeloMarcador - 1;
        }
    }
}

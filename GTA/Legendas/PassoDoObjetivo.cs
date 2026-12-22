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

        /// <summary>O último objetivo manda mirar sem falar em atirar, como "Mire nos reféns".</summary>
        private bool _objetivoSoMirar;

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

        /// <summary>
        /// Como mirar e, sempre, se é pra atirar. Um engano aqui faz a missão falhar: atira-se
        /// no inimigo; num marcado que não é inimigo (um refém), só se o objetivo mandar.
        /// </summary>
        private string ComoMirar(Ped eu, Blip alvo)
        {
            // Um ponto do mapa sem nada em cima não é coisa de mirar.
            if (alvo.Entity == null)
                return "";

            bool podeSerRefem = alvo.Entity is Ped pessoa && !InimigosVivos().Contains(pessoa);
            if (_objetivoSoMirar)
                return TeclaDeMirar(eu) + " " + Texto.De("Só mire, não atire.");
            if (podeSerRefem)
                return TeclaDeMirar(eu) + " " + Texto.De("Só atire se o objetivo mandar.");

            return PodeEnsinarAMirar(eu, out string mirar) && TeclaDoJogo.TentarDoJogador(Control.Attack, out string atirar)
                ? " " + Texto.De("Segure {0}. Quando ouvir \"Mira presa\", atire com {1}.", mirar, atirar)
                : "";
        }

        private string TeclaDeMirar(Ped eu) =>
            PodeEnsinarAMirar(eu, out string mirar)
                ? " " + Texto.De("Pra mirar, segure {0}. A mira trava sozinha.", mirar)
                : "";

        /// <summary>Conta uma das vezes de ensinar a tecla, se ainda há.</summary>
        private bool PodeEnsinarAMirar(Ped eu, out string mirar)
        {
            mirar = null;
            if (_ensinouAMirar >= VezesQueEnsinaAMirar || !MiraPresaVale || !Armas.EhDeFogo(eu.Weapons.Current)
                || !ControlesDoJogador.NoTecladoEMouse()
                || !TeclaDoJogo.TentarDoJogador(Control.Aim, out mirar))
                return false;

            _ensinouAMirar++;
            return true;
        }

        /// <summary>Liga o bipe até o alvo, se o jogador não está seguindo outra coisa. No que é pra atirar, quem guia é a mira. True se ligou.</summary>
        private bool BiparAteOObjetivo(Blip alvo, CorDoObjetivo cor)
        {
            bool jogadorEscolheuOutro = EstaSeguindoAlvo && !_bipeEhDoObjetivo;
            if (!Legendas.BipeAteOObjetivo || !Game.IsMissionActive || jogadorEscolheuOutro)
                return false;

            if (cor == CorDoObjetivo.Vermelho)
            {
                PararDeSeguir();
                return false;
            }

            SeguirMarcador(alvo, NomeDoMarcador(alvo));
            _bipeEhDoObjetivo = true;
            return true;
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

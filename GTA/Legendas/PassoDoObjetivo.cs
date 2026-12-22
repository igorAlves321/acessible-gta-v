using GTA;
using GTA.Math;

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

        // Longe, sempre tem algo no meio, e a parede não diz nada sobre o caminho.
        private const float AteOndeProcuraParedeM = 60f;

        // O marcador fica no chão, e às vezes meio dentro de um balcão ou da parede.
        private const float AlturaDoPeitoM = 1f;
        private const float PertoDoAlvoM = 1.5f;

        private int _ensinouAMirar;

        /// <summary>O último objetivo manda mirar sem falar em atirar, como "Mire nos reféns".</summary>
        private bool _objetivoSoMirar;

        /// <summary>O último objetivo manda atirar, como "Mate os policiais".</summary>
        private bool _objetivoDeAtirar;

        /// <summary>O bipe foi ligado pelo objetivo, e não pelo jogador.</summary>
        private static bool _bipeEhDoObjetivo;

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
            if (podeSerRefem && !_objetivoDeAtirar)
                return TeclaDeMirar(eu) + " " + Texto.De("Só atire se o objetivo mandar.");

            return PodeEnsinarAMirar(eu, out string mirar) && TentarBotao(Control.Attack, out string atirar)
                ? " " + Texto.De("Segure {0}. Quando ouvir \"Mira presa\", atire com {1}.", mirar, atirar)
                : "";
        }

        private string TeclaDeMirar(Ped eu) =>
            PodeEnsinarAMirar(eu, out string mirar)
                ? " " + Texto.De("Pra mirar, segure {0}. A mira trava sozinha.", mirar)
                : "";

        /// <summary>A tecla de mirar ou atirar ou, jogando no controle, o gatilho de fábrica.</summary>
        private static bool TentarBotao(Control controle, out string botao)
        {
            if (ControlesDoJogador.NoTecladoEMouse())
                return TeclaDoJogo.TentarDoJogador(controle, out botao);

            botao = controle == Control.Aim ? "LT" : "RT";
            return true;
        }

        /// <summary>Conta uma das vezes de ensinar a tecla, se ainda há.</summary>
        private bool PodeEnsinarAMirar(Ped eu, out string mirar)
        {
            mirar = null;
            if (_ensinouAMirar >= VezesQueEnsinaAMirar || !MiraPresaVale || !Armas.EhDeFogo(eu.Weapons.Current)
                || !TentarBotao(Control.Aim, out mirar))
                return false;

            _ensinouAMirar++;
            return true;
        }

        /// <summary>Liga o bipe até o alvo, no lugar do que estivesse seguindo: em missão, o destino é o objetivo. No que é pra atirar, quem guia é a mira. True se ligou.</summary>
        private bool BiparAteOObjetivo(Blip alvo, CorDoObjetivo cor)
        {
            if (!Legendas.BipeAteOObjetivo || !Game.IsMissionActive)
                return false;

            // Vermelho sem ordem de mirar nem atirar também é lugar pra ir: "Vá até o segurança".
            if (cor == CorDoObjetivo.Vermelho && (_objetivoSoMirar || _objetivoDeAtirar))
            {
                PararDeSeguir();
                PararPilotoPraMirar();
                return false;
            }

            SeguirMarcador(alvo, NomeDoMarcador(alvo));
            _bipeEhDoObjetivo = true;
            return true;
        }

        /// <summary>O bipe aponta em linha reta: com parede no meio, diz que tem que dar a volta e que o piloto leva.</summary>
        private string AvisoDeParedeAte(Blip alvo)
        {
            Ped eu = Game.Player.Character;
            if (eu.IsInVehicle() || _pilotoLigado || VaiContinuarProObjetivo())
                return "";

            Vector3 de = Corpo.Peito(eu);
            Vector3 ate = alvo.Position + Vector3.WorldUp * AlturaDoPeitoM;
            float distancia = de.DistanceTo(ate);
            if (distancia > AteOndeProcuraParedeM)
                return "";

            RaycastResult raio = World.Raycast(de, ate, IntersectFlags.Map, eu);
            if (!raio.DidHit || raio.HitPosition.DistanceTo(ate) < PertoDoAlvoM)
                return "";

            string aviso = " " + Texto.De("Tem parede no meio, dê a volta.");
            // No controle não tem tecla do piloto: ele fica no menu do mod.
            if (!ControlesDoJogador.NoTecladoEMouse())
                return !_config.Controle.Ligado ? aviso : aviso + " " + Texto.De(
                    "Ou abra o menu do mod com {0}, vá em Comandos e escolha Piloto automático.", _config.Controle.Atalho);

            string tecla = NomeDaTeclaDoMod(Acoes.AlternarPilotoAutomatico);
            return tecla == null ? aviso : aviso + " " + Texto.De("Ou aperte {0}, e o piloto leva você.", tecla);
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

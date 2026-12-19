using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala quem está destacado na roda de trocar de personagem, antes de o jogador
    /// soltar a tecla. Na roda, quem escolhe é o mouse ou o analógico direito; aqui
    /// as setas também escolhem, porque sem ver não dá pra apontar com o mouse.
    /// </summary>
    public partial class ModPrincipal
    {
        private const float ApontarTudo = 1f;
        private const int EsperaPraAvisarDaRodaMs = 400;

        private static readonly LugarNaRoda[] PersonagensDaRoda =
            { LugarNaRoda.Michael, LugarNaRoda.Franklin, LugarNaRoda.Trevor };

        private readonly Persistencia _segurandoARoda = new Persistencia();
        private RodaDePersonagens _roda;
        private LugarNaRoda? _destacadoNaRoda;
        private bool _avisouQueNaoLeARoda;

        private void TickTrocaDePersonagem()
        {
            if (_roda == null)
                _roda = new RodaDePersonagens();

            if (!_roda.DaPraLer)
            {
                AvisarQueNaoLeARoda();
                return;
            }

            LugarNaRoda? destacado = _roda.Destacado();
            if (destacado != null)
                EscolherNaRodaComAsSetas();
            if (destacado == _destacadoNaRoda)
                return;

            bool abriu = _destacadoNaRoda == null;
            _destacadoNaRoda = destacado;
            if (destacado == null)
                return;

            string texto = NomeNaRoda(destacado.Value) + (abriu ? OutrosNaRoda(destacado.Value) : "");
            Fala.ResponderTecla(() => Fala.Pedir(texto));
        }

        private string NomeNaRoda(LugarNaRoda lugar)
        {
            // Soltar aqui sai do modo história, e o Script Hook V fecha o jogo.
            if (lugar == LugarNaRoda.Online)
                return Texto.De("GTA Online. Não solte aqui, volte pra um personagem.");
            if (lugar == PersonagemDeAgora())
                return Texto.De("{0}, atual.", lugar);

            return _roda.Liberado(lugar) ? lugar + "." : Texto.De("{0}, não liberado agora.", lugar);
        }

        private string OutrosNaRoda(LugarNaRoda destacado)
        {
            string[] outros = PersonagensDaRoda
                .Where(lugar => lugar != destacado && _roda.Liberado(lugar))
                .Select(lugar => lugar.ToString())
                .ToArray();
            return " " + (outros.Length == 0
                ? Texto.De("Nenhum outro liberado.")
                : Texto.De("Também: {0}.", outros.Aggregate((antes, nome) => Texto.De("{0} e {1}", antes, nome))));
        }

        private static LugarNaRoda? PersonagemDeAgora()
        {
            switch ((PedHash)Game.Player.Character.Model.Hash)
            {
                case PedHash.Michael:
                    return LugarNaRoda.Michael;
                case PedHash.Franklin:
                    return LugarNaRoda.Franklin;
                case PedHash.Trevor:
                    return LugarNaRoda.Trevor;
                default:
                    return null;
            }
        }

        /// <summary>Esquerda é Michael, cima é Franklin, direita é Trevor. Baixo é o Online, e fica de fora.</summary>
        private static void EscolherNaRodaComAsSetas()
        {
            // Senão a seta pra cima abre o celular no meio da escolha.
            Game.DisableControlThisFrame(Control.Phone);

            if (Apertado(Control.PhoneLeft))
                ApontarNaRoda(-ApontarTudo, 0f);
            else if (Apertado(Control.PhoneRight))
                ApontarNaRoda(ApontarTudo, 0f);
            else if (Apertado(Control.PhoneUp))
                ApontarNaRoda(0f, -ApontarTudo);
        }

        private static void ApontarNaRoda(float lado, float altura)
        {
            Function.Call(Hash.SET_CONTROL_VALUE_NEXT_FRAME, 0, (int)Control.WeaponWheelLeftRight, lado);
            Function.Call(Hash.SET_CONTROL_VALUE_NEXT_FRAME, 0, (int)Control.WeaponWheelUpDown, altura);
        }

        private static bool Apertado(Control controle) => Game.IsControlPressed(controle)
            || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)controle);

        private void AvisarQueNaoLeARoda()
        {
            bool segurando = _segurandoARoda.Durou(
                Apertado(Control.CharacterWheel), Game.GameTime, EsperaPraAvisarDaRodaMs);
            if (!segurando || _avisouQueNaoLeARoda)
                return;

            _avisouQueNaoLeARoda = true;
            Fala.Pedir(Texto.De("Nesta versão do jogo não consigo ler a roda de personagens. "
                + "F5 é Michael, F6 é Franklin, F7 é Trevor."), PrioridadeDaFala.Critica);
        }
    }
}

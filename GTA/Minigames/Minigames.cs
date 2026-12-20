using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace GtaAcessivel
{
    /// <summary>
    /// Minigames das missões: ao começar uma missão que tem um minigame só de tela
    /// (ioga, tortura, hacking...), o mod diz qual é e a tecla que explica. A tecla
    /// explica o minigame da missão de agora, com as palavras do mod.
    /// </summary>
    public partial class ModPrincipal
    {
        // A missão roda por minutos: conferir uma vez por segundo basta e não pesa.
        private const int IntervaloDosMinigamesMs = 1000;

        // Um script que some por um instante (troca de trecho) não vira "acabou" e "começou" de novo.
        private const int MissaoFirmeMs = 3000;

        private readonly Intervalo _conferirMinigames = new Intervalo(IntervaloDosMinigamesMs);
        private readonly MudancaEstavel<MinigameDaHistoria> _minigameDaMissao = new MudancaEstavel<MinigameDaHistoria>(MissaoFirmeMs);
        private MinigameDaHistoria _minigameAtual;
        private readonly ToqueDuplo _toqueDoMinigame = new ToqueDuplo();
        private bool _minigamesConferidos;

        private void TickMinigames()
        {
            if (!_conferirMinigames.Passou(Relogio.Agora))
                return;

            MinigameDaHistoria rodando = MinigameRodando();
            if (!_minigamesConferidos)
            {
                // A primeira leitura só é guardada pela MudancaEstavel: aqui ela também vale,
                // pra quem carrega o jogo já no meio da missão ouvir o aviso.
                _minigamesConferidos = true;
                _minigameDaMissao.Mudou(rodando, Relogio.Agora);
                MudouOMinigame(rodando);
                return;
            }

            if (_minigameDaMissao.Mudou(rodando, Relogio.Agora))
                MudouOMinigame(rodando);
        }

        private void MudouOMinigame(MinigameDaHistoria rodando)
        {
            _minigameAtual = rodando;
            if (rodando == null)
                return;

            Log.Info("Minigames: missão com minigame de " + rodando.Nome + ".");
            string tecla = NomeDaTeclaDoMod(Acoes.ExplicarMinigame) ?? NomeDaTeclaDoMod(Acoes.RepetirTelaDeFalha);
            Fala.Pedir(tecla == null
                ? Texto.De("Esta missão tem minigame: {0}. O menu Comandos explica.", Texto.De(rodando.Nome))
                : Texto.De("Esta missão tem minigame: {0}. {1} explica.", Texto.De(rodando.Nome), tecla));
        }

        private static MinigameDaHistoria MinigameRodando() =>
            MinigamesConhecidos.Todos.FirstOrDefault(minigame => minigame.MissaoRodando);

        /// <summary>Ctrl+NumPad 1 numa missão com minigame. Um toque: explica. Dois toques: eco dos analógicos.</summary>
        private void MinigameNaTecla()
        {
            if (_toqueDoMinigame.Apertou(Relogio.Agora))
                AlternarEcoDosAnalogicos();
            else
                ExplicarMinigame();
        }

        /// <summary>Explica o minigame da missão de agora. Conferido na hora: o aviso pode ter vindo há um segundo.</summary>
        private void ExplicarMinigame()
        {
            MinigameDaHistoria rodando = MinigameRodando() ?? _minigameAtual;
            if (rodando == null)
            {
                Fala.Pedir(Texto.De("Nenhuma missão com minigame conhecido agora."));
                return;
            }

            Fala.Pedir(Texto.De(rodando.Explicacao));
        }

        // Como o teclado numérico é dito nas falas do mod: "Ctrl+NumPad 7", "NumPad ponto".
        private static readonly Dictionary<Keys, string> NomesDoNumerico = new Dictionary<Keys, string>
        {
            [Keys.Decimal] = "NumPad ponto",
            [Keys.Add] = "NumPad mais",
            [Keys.Subtract] = "NumPad menos",
            [Keys.Multiply] = "NumPad asterisco",
            [Keys.Divide] = "NumPad barra",
        };

        /// <summary>A tecla do mod configurada pra uma ação, em palavras, ou null se ela não tem tecla.</summary>
        private string NomeDaTeclaDoMod(string acao)
        {
            Keys tecla = _teclas.TeclaDe(acao);
            Keys codigo = tecla & Keys.KeyCode;
            if (codigo == Keys.None)
                return null;

            var partes = new List<string>();
            if ((tecla & Keys.Control) != 0)
                partes.Add("Ctrl");
            if ((tecla & Keys.Shift) != 0)
                partes.Add("Shift");
            if ((tecla & Keys.Alt) != 0)
                partes.Add("Alt");

            if (codigo >= Keys.NumPad0 && codigo <= Keys.NumPad9)
                partes.Add("NumPad " + (codigo - Keys.NumPad0));
            else
                partes.Add(NomesDoNumerico.TryGetValue(codigo, out string nome) ? Texto.De(nome) : codigo.ToString());

            return string.Join("+", partes);
        }
    }
}

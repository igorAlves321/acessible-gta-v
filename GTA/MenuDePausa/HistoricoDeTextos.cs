using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace GtaAcessivel
{
    /// <summary>
    /// Os últimos textos que o jogo mostrou na tela, pro Resumo do menu de pausa. O
    /// jogo guarda os dele, mas só deixa perguntar se existem, e não o que dizem.
    ///
    /// Objetivo e diálogo saem no mesmo lugar da tela. A regra pra separar: fala de
    /// personagem vem marcada com "~z~" (é o que faz ela sumir com as legendas
    /// desligadas); objetivo vem com uma cor no meio, no nome do alvo ou do lugar.
    /// Sem marca nenhuma, é diálogo.
    /// </summary>
    internal sealed class HistoricoDeTextos
    {
        private const int MaximoDeTextos = 20;

        /// <summary>Quantos textos crus vão pro log, pra conferir a regra acima sem encher o arquivo.</summary>
        private const int TextosNoLog = 40;

        private const string MarcaDeDialogo = "~z~";

        // Amarelo, azul, verde, vermelho, laranja e roxo, ou uma cor em HTML.
        private static readonly Regex Cor =
            new Regex("~[ybgrop]~|~HUD_COLOUR_|<font[^>]*color", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex Botao = new Regex("~INPUT[^~]*~", RegexOptions.Compiled);
        private static readonly Regex Quebra = new Regex("~n~|<br\\s*/?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Codigo = new Regex("~[^~]*~|<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex Espacos = new Regex("\\s+", RegexOptions.Compiled);

        private readonly List<string> _ajudas = new List<string>();
        private readonly List<string> _dialogos = new List<string>();
        private string _ultimaLegenda;
        private string _ultimaAjuda;
        private int _noLog;

        /// <summary>Do mais novo pro mais velho.</summary>
        public IReadOnlyList<string> Ajudas => _ajudas;

        /// <summary>Do mais novo pro mais velho.</summary>
        public IReadOnlyList<string> Dialogos => _dialogos;

        /// <summary>O último objetivo da missão de agora, ou null.</summary>
        public string Objetivo { get; private set; }

        public void AcabouAMissao() => Objetivo = null;

        public void GuardarLegenda(string cru)
        {
            if (string.IsNullOrWhiteSpace(cru) || cru == _ultimaLegenda)
                return;

            _ultimaLegenda = cru;
            bool objetivo = !cru.Contains(MarcaDeDialogo) && Cor.IsMatch(cru);
            Anotar(objetivo ? "objetivo" : "diálogo", cru);

            string texto = Limpar(cru);
            if (texto.Length == 0)
                return;

            if (objetivo)
                Objetivo = texto;
            else
                Guardar(_dialogos, texto);
        }

        public void GuardarAjuda(string cru)
        {
            if (string.IsNullOrWhiteSpace(cru) || cru == _ultimaAjuda)
                return;

            _ultimaAjuda = cru;
            Anotar("ajuda", cru);
            string texto = Limpar(cru);
            if (texto.Length > 0)
                Guardar(_ajudas, texto);
        }

        private static void Guardar(List<string> lista, string texto)
        {
            // A mesma ajuda volta muitas vezes: fica uma só, a mais nova.
            lista.Remove(texto);
            lista.Insert(0, texto);
            if (lista.Count > MaximoDeTextos)
                lista.RemoveAt(lista.Count - 1);
        }

        private static string Limpar(string cru)
        {
            string comTeclas = Botao.Replace(cru, " " + Texto.De("(uma tecla)") + " ");
            return Espacos.Replace(Codigo.Replace(Quebra.Replace(comTeclas, " "), ""), " ").Trim();
        }

        private void Anotar(string tipo, string cru)
        {
            if (_noLog >= TextosNoLog)
                return;

            _noLog++;
            Log.Info("Resumo: " + tipo + ", texto cru: " + cru);
        }
    }
}

using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Os últimos textos que o jogo mostrou na tela, pro Resumo do menu de pausa. O
    /// jogo guarda os dele, mas só deixa perguntar se existem, e não o que dizem.
    /// Como separar objetivo de diálogo está no TextoCruDoJogo.
    /// </summary>
    internal sealed class HistoricoDeTextos
    {
        private const int MaximoDeTextos = 20;

        /// <summary>Quantos textos crus vão pro log, pra conferir a regra acima sem encher o arquivo.</summary>
        private const int TextosNoLog = 40;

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
            bool objetivo = TextoCruDoJogo.EhObjetivo(cru);
            Anotar(objetivo ? "objetivo" : "diálogo", cru);

            string texto = TextoCruDoJogo.Limpar(cru);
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
            string texto = TextoCruDoJogo.Limpar(cru);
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

        private void Anotar(string tipo, string cru)
        {
            if (_noLog >= TextosNoLog)
                return;

            _noLog++;
            Log.Info("Resumo: " + tipo + ", texto cru: " + cru);
        }
    }
}

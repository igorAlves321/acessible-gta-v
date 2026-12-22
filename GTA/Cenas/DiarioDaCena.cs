using System.Globalization;

namespace GtaAcessivel
{
    /// <summary>
    /// Anota no log o tempo de cada cena: qual é, quanto dura, quando cada fala de
    /// personagem começa, quando troca de parte e quando cada trecho da
    /// audiodescrição saiu. Sem o texto das falas. É com esse log que os tempos
    /// do arquivo de audiodescrição são acertados depois de jogar.
    /// </summary>
    internal sealed class DiarioDaCena
    {
        private string _nome;
        private bool _legendaNaTela;
        private int _parte;
        private int _ultimoTempo;

        public void Comecou(string nome, int trechos, int duracaoMs)
        {
            _nome = nome ?? "sem nome conhecido";
            _legendaNaTela = false;
            _parte = 0;
            _ultimoTempo = 0;
            string audiodescricao = trechos > 0 ? "audiodescrição com " + trechos + " trechos"
                : nome == null ? "sem audiodescrição" : "conhecida, ainda sem audiodescrição";
            Log.Info("Cena " + _nome + " começou: " + audiodescricao + ", dura " + Segundos(duracaoMs) + ".");
        }

        /// <summary>Uma vez por olhada na cena: anota a fala que começou e a parte que trocou.</summary>
        public void Acompanhar(int tempoMs, bool legendaNaTela, int parte)
        {
            _ultimoTempo = tempoMs;
            if (legendaNaTela && !_legendaNaTela)
                Log.Info("Cena " + _nome + ": fala de personagem aos " + Segundos(tempoMs) + ".");
            _legendaNaTela = legendaNaTela;

            if (parte != _parte)
            {
                Log.Info("Cena " + _nome + ": parte " + parte + " aos " + Segundos(tempoMs) + ".");
                _parte = parte;
            }
        }

        public void Falou(int indice, TrechoDaCena trecho, int tempoMs, bool vozGravada)
        {
            string como = vozGravada ? " na voz gravada" : " pelo leitor";
            Log.Info("Cena " + _nome + ": trecho " + (indice + 1) + " (previsto aos " + Segundos(trecho.Milissegundo)
                + ") falado aos " + Segundos(tempoMs) + como + ".");
        }

        /// <summary>Se a cena andou quase o mesmo que a espera durou, o jogo não obedeceu à velocidade.</summary>
        public void Esperou(EsperaFeita espera)
        {
            Log.Info("Cena " + _nome + ": esperou a audiodescrição por " + Segundos(espera.DurouMs)
                + ", e a cena andou " + Segundos(espera.CenaAndouMs) + ".");
        }

        public void Acabou(int naoFalados)
        {
            if (_nome == null)
                return;

            string sobra = naoFalados > 0 ? ", " + naoFalados + " trechos não chegaram a sair" : "";
            Log.Info("Cena " + _nome + " acabou perto dos " + Segundos(_ultimoTempo) + sobra + ".");
            _nome = null;
        }

        private static string Segundos(int milissegundos) =>
            (milissegundos / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s";
    }
}

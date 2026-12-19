using System;
using System.IO;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Avisa por voz quando o jogo começa a entrar no GTA Online.
    ///
    /// O Script Hook V fecha o GTA V sozinho quando o jogador vai pro Online, e
    /// o mod não tem como impedir isso. O que dá pra fazer é perceber o começo da
    /// troca e falar o motivo antes do jogo fechar. O NVDA continua falando
    /// mesmo depois que o jogo fecha.
    ///
    /// Também grava um arquivo de marca em ModSettings, que o IniciadorGtaAcessivel
    /// lê depois que o jogo fecha pra explicar o que aconteceu.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloProtecaoOnlineMs = 250;

        private int _ultimaChecagemOnline;
        private bool _avisouOnline;

        public static string ArquivoMarcaOnline =>
            Path.Combine(Caminhos.PastaDeConfiguracao, "gtaAcessivel-online.txt");

        private void TickProtecaoOnline()
        {
            if (_avisouOnline)
                return;

            int agora = Game.GameTime;
            if (agora - _ultimaChecagemOnline < IntervaloProtecaoOnlineMs)
                return;
            _ultimaChecagemOnline = agora;

            if (!EntrandoNoOnline())
                return;

            _avisouOnline = true;
            Log.Info("Troca para o GTA Online detectada.");
            GravarMarcaOnline();
            Fala.Pedir(
                "Atenção: não é possível jogar online com o mod ligado. O Script Hook V vai fechar o jogo.",
                PrioridadeDaFala.Critica);
        }

        /// <summary>
        /// No modo história nenhuma destas é verdadeira. Elas viram verdadeiras
        /// quando o jogo começa a montar uma sessão do Online.
        /// </summary>
        private static bool EntrandoNoOnline()
        {
            return Function.Call<bool>(Hash.NETWORK_IS_TRANSITION_STARTED)
                || Function.Call<bool>(Hash.NETWORK_IS_IN_TRANSITION)
                || Function.Call<bool>(Hash.NETWORK_IS_SESSION_STARTED);
        }

        private static void GravarMarcaOnline()
        {
            try
            {
                Directory.CreateDirectory(Caminhos.PastaDeConfiguracao);
                File.WriteAllText(ArquivoMarcaOnline, DateTime.Now.ToString("o"));
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra gravar a marca do Online.", ex);
            }
        }
    }
}

using System;
using NAudio.Wave;

namespace GtaAcessivel
{
    /// <summary>
    /// Toca uma fala gravada (.mp3 ou .wav) de cada vez, com o NAudio, e diz se
    /// ainda está tocando. Serve pra quem quer uma voz gravada no lugar do leitor
    /// de tela. Diferente de Sons, que toca vários sons curtos ao mesmo tempo:
    /// aqui uma fala nova corta a anterior, pra duas não se atropelarem.
    /// Só na thread do script.
    /// </summary>
    public static class VozGravada
    {
        private static IWavePlayer _saida;
        private static AudioFileReader _leitor;

        /// <summary>Tem uma fala gravada tocando ou pausada no meio.</summary>
        public static bool Tocando
        {
            get
            {
                var saida = _saida;
                return saida != null && saida.PlaybackState != PlaybackState.Stopped;
            }
        }

        /// <summary>
        /// Toca o arquivo, cortando a fala gravada que estiver tocando. False se não
        /// deu (o motivo vai pro log): quem chamou fala o texto pelo leitor no lugar.
        /// </summary>
        /// <param name="volume">De 0 a 1.</param>
        public static bool Tocar(string arquivo, float volume = 1f)
        {
            Parar();
            AudioFileReader leitor = null;
            WaveOutEvent saida = null;
            try
            {
                leitor = new AudioFileReader(arquivo) { Volume = Numeros.Limitar01(volume) };
                saida = new WaveOutEvent();
                saida.Init(leitor);
                saida.PlaybackStopped += (s, e) =>
                {
                    if (e.Exception != null)
                        Log.Erro("A fala gravada parou com erro: " + arquivo, e.Exception);
                };
                saida.Play();
                _saida = saida;
                _leitor = leitor;
                return true;
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra tocar a fala gravada " + arquivo + ".", ex);
                saida?.Dispose();
                leitor?.Dispose();
                return false;
            }
        }

        /// <summary>Segura a fala no ponto em que está (menu de pausa do jogo aberto).</summary>
        public static void Pausar()
        {
            if (_saida?.PlaybackState == PlaybackState.Playing)
                _saida.Pause();
        }

        /// <summary>Continua a fala que foi pausada.</summary>
        public static void Continuar()
        {
            if (_saida?.PlaybackState == PlaybackState.Paused)
                _saida.Play();
        }

        public static void Parar()
        {
            var saida = _saida;
            var leitor = _leitor;
            _saida = null;
            _leitor = null;
            if (saida == null)
                return;

            Limpeza.Tentar("a fala gravada", () =>
            {
                saida.Stop();
                saida.Dispose();
            });
            if (leitor != null)
                Limpeza.Tentar("o arquivo da fala gravada", leitor.Dispose);
        }
    }
}

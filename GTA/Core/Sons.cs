using System;
using System.Collections.Generic;
using System.IO;
using NAudio.Wave;

namespace GtaAcessivel
{
    /// <summary>
    /// Toca os sons curtos do mod (bipes, avisos) com o NAudio.
    /// Os .wav ficam em scripts\GtaAcessivel\sons\ e são chamados pelo nome
    /// sem extensão, ex.: Sons.Tocar("alvo").
    /// </summary>
    public static class Sons
    {
        private static readonly List<IWavePlayer> Tocando = new List<IWavePlayer>();

        public static string Pasta => Path.Combine(Caminhos.PastaDoMod, "sons");

        /// <param name="volume">De 0 a 1.</param>
        public static void Tocar(string nome, float volume = 1f)
        {
            string arquivo = Path.Combine(Pasta, nome + ".wav");
            if (!File.Exists(arquivo))
            {
                Log.Erro("Som não encontrado: " + arquivo);
                return;
            }

            try
            {
                var leitor = new AudioFileReader(arquivo) { Volume = Math.Max(0f, Math.Min(1f, volume)) };
                var saida = new WaveOutEvent();
                saida.Init(leitor);
                saida.PlaybackStopped += (s, e) =>
                {
                    lock (Tocando)
                        Tocando.Remove(saida);
                    saida.Dispose();
                    leitor.Dispose();
                };

                lock (Tocando)
                    Tocando.Add(saida);
                saida.Play();
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao tocar " + nome + ".", ex);
            }
        }

        public static void PararTodos()
        {
            lock (Tocando)
            {
                foreach (var saida in Tocando.ToArray())
                    saida.Stop();
            }
        }
    }
}

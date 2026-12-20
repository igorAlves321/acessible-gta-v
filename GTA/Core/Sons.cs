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
    /// Som que falta ou que não toca é falado uma vez só, pra não repetir a cada bipe.
    /// </summary>
    public static class Sons
    {
        private static readonly List<IWavePlayer> Tocando = new List<IWavePlayer>();
        private static bool _avisouArquivoFaltando;
        private static bool _avisouErro;

        public static string Pasta => Path.Combine(Caminhos.PastaDoMod, "sons");

        /// <summary>Só na thread do script: um erro aqui vira fala.</summary>
        /// <param name="volume">De 0 a 1.</param>
        public static void Tocar(string nome, float volume = 1f)
        {
            string arquivo = Path.Combine(Pasta, nome + ".wav");
            if (!File.Exists(arquivo))
            {
                Log.Erro("Som não encontrado: " + arquivo);
                AvisarUmaVez(ref _avisouArquivoFaltando, Texto.De("Falta o som {0} na pasta do mod. Veja o log.", nome));
                return;
            }

            try
            {
                var leitor = new AudioFileReader(arquivo) { Volume = Numeros.Limitar01(volume) };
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
                AvisarUmaVez(ref _avisouErro, Texto.De("Os sons do mod não vão tocar. Veja o log."));
            }
        }

        private static void AvisarUmaVez(ref bool avisou, string texto)
        {
            if (avisou)
                return;

            avisou = true;
            Fala.Pedir(texto, PrioridadeDaFala.Critica);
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

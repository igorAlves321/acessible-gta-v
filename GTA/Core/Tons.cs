using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace GtaAcessivel
{
    public enum FormaDoTom
    {
        /// <summary>Tom limpo.</summary>
        Seno,

        /// <summary>Tom áspero, que zumbe.</summary>
        Serra,
    }

    /// <summary>
    /// Tons gerados na hora (sem arquivo .wav), pra avisos que mudam de altura
    /// ou de ritmo conforme a urgência, como os do assistente de direção.
    /// Uma saída de áudio só, aberta no primeiro tom, com um mixer: vários tons
    /// podem tocar juntos sem abrir um dispositivo por bipe.
    /// </summary>
    public static class Tons
    {
        private const int TaxaDeAmostragem = 44100;

        private static WaveOutEvent _saida;
        private static MixingSampleProvider _mixer;
        private static bool _falhou;

        /// <param name="frequencia">Em Hz.</param>
        /// <param name="duracaoMs">Duração do tom.</param>
        /// <param name="volume">De 0 a 1.</param>
        public static void Tocar(float frequencia, int duracaoMs, FormaDoTom forma, float volume)
        {
            if (!Abrir())
                return;

            try
            {
                var gerador = new SignalGenerator(TaxaDeAmostragem, 1)
                {
                    Type = forma == FormaDoTom.Serra ? SignalGeneratorType.SawTooth : SignalGeneratorType.Sin,
                    Frequency = frequencia,
                    Gain = Math.Max(0f, Math.Min(1f, volume)),
                };

                _mixer.AddMixerInput(gerador.Take(TimeSpan.FromMilliseconds(duracaoMs)));
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao tocar um tom.", ex);
            }
        }

        public static void Encerrar()
        {
            try
            {
                _saida?.Stop();
                _saida?.Dispose();
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao fechar a saída dos tons.", ex);
            }
            finally
            {
                _saida = null;
                _mixer = null;
            }
        }

        private static bool Abrir()
        {
            if (_mixer != null)
                return true;
            if (_falhou)
                return false;

            try
            {
                _mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(TaxaDeAmostragem, 1))
                {
                    // Continua tocando silêncio entre os tons, sem fechar a saída.
                    ReadFully = true,
                };
                _saida = new WaveOutEvent { DesiredLatency = 80 };
                _saida.Init(_mixer);
                _saida.Play();
                return true;
            }
            catch (Exception ex)
            {
                _falhou = true;
                _mixer = null;
                Log.Erro("Não deu pra abrir a saída de som dos tons.", ex);
                Fala.Pedir("Os tons do mod não vão tocar. Veja o log.", PrioridadeDaFala.Critica);
                return false;
            }
        }
    }
}

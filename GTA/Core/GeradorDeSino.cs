using System;
using NAudio.Wave;

namespace GtaAcessivel
{
    /// <summary>Gera um TomDeSino estéreo, amostra por amostra. Roda na thread do NAudio.</summary>
    internal sealed class GeradorDeSino : ISampleProvider
    {
        // Pontas curtas pra não estalar: a batida continua seca e o fim some.
        private const float RampaDoComecoS = 0.001f;
        private const float RampaDoFimS = 0.08f;

        private readonly ParcialDoSino[] _parciais;
        private readonly double _nota;
        private readonly float _ganhoEsquerda;
        private readonly float _ganhoDireita;
        private readonly int _amostrasDeAtraso;
        private readonly int _amostrasDoToque;
        private int _posicao;

        public GeradorDeSino(TomDeSino tom, float volumeGeral, int taxa)
        {
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(taxa, 2);
            _parciais = tom.Parciais;
            _nota = tom.Nota;

            // Pan de potência constante, como nos outros tons.
            double angulo = (Numeros.Limitar(tom.Lado, -1f, 1f) + 1.0) * Math.PI / 4.0;
            float ganho = Numeros.Limitar01(tom.Volume) * Numeros.Limitar01(volumeGeral);
            _ganhoEsquerda = ganho * (float)Math.Cos(angulo);
            _ganhoDireita = ganho * (float)Math.Sin(angulo);

            _amostrasDeAtraso = (int)(Math.Max(0f, tom.Atraso) * taxa);
            _amostrasDoToque = Math.Max(1, (int)(tom.Duracao * taxa));
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            int quadros = Math.Min(count / 2, _amostrasDeAtraso + _amostrasDoToque - _posicao);
            for (int i = 0; i < quadros; i++, _posicao++)
            {
                float amostra = _posicao < _amostrasDeAtraso ? 0f : Amostra(_posicao - _amostrasDeAtraso);
                buffer[offset + i * 2] = amostra * _ganhoEsquerda;
                buffer[offset + i * 2 + 1] = amostra * _ganhoDireita;
            }

            // Devolver menos que o pedido faz o mixer tirar este toque da lista.
            return quadros * 2;
        }

        private float Amostra(int noToque)
        {
            double segundos = (double)noToque / WaveFormat.SampleRate;
            double soma = 0.0;
            foreach (ParcialDoSino parcial in _parciais)
                soma += parcial.Forca * Math.Exp(-segundos / parcial.Queda)
                    * Math.Sin(2.0 * Math.PI * parcial.Frequencia * _nota * segundos);

            double ateOFim = (double)(_amostrasDoToque - noToque) / WaveFormat.SampleRate;
            double ponta = Math.Min(1.0, Math.Min(segundos / RampaDoComecoS, ateOFim / RampaDoFimS));
            return (float)(soma * ponta);
        }
    }
}

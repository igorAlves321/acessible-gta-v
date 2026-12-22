using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace GtaAcessivel
{
    public enum FormaDeOnda
    {
        /// <summary>Limpo.</summary>
        Seno,

        /// <summary>Macio.</summary>
        Triangulo,

        /// <summary>Oco, de videogame antigo.</summary>
        Quadrada,

        /// <summary>Áspero, que zumbe.</summary>
        DenteDeSerra,
    }

    /// <summary>Um bipe gerado na hora: nota, duração, volume e lado.</summary>
    public struct Tom
    {
        /// <summary>Nota no começo do bipe, em Hz.</summary>
        public float Frequencia;

        /// <summary>Nota no fim do bipe, em Hz. Zero = igual ao começo (sem deslizar).</summary>
        public float FrequenciaFinal;

        /// <summary>Duração em segundos.</summary>
        public float Duracao;

        /// <summary>De 0 a 1.</summary>
        public float Volume;

        /// <summary>-1 = só esquerda, 0 = meio, 1 = só direita.</summary>
        public float Lado;

        /// <summary>Silêncio antes do bipe, em segundos. Serve pra tocar dois bipes em sequência.</summary>
        public float Atraso;

        public FormaDeOnda Onda;
    }

    /// <summary>
    /// Tons gerados na hora (sem arquivo .wav), pra avisos que mudam de altura,
    /// ritmo ou lado, como os do assistente de direção, os do radar e o bipe do alvo.
    /// Uma saída de áudio estéreo só, aberta no primeiro tom, com um mixer:
    /// vários tons podem tocar juntos sem abrir um dispositivo por bipe.
    ///
    /// Tocar() é chamado da thread do script; a geração das amostras roda na
    /// thread do NAudio, que nunca chama native nem a Fala.
    /// </summary>
    public static class Tons
    {
        private const int TaxaDeAmostragem = 44100;

        private static WaveOutEvent _saida;
        private static MixingSampleProvider _mixer;
        private static bool _falhou;

        public static bool Ativo => _saida != null;

        /// <summary>
        /// De 0 a 1: multiplica o volume de todo tom. Não vai no volume da saída
        /// porque ela está dentro do processo do jogo, e baixaria o jogo junto.
        /// </summary>
        public static float VolumeGeral { get; set; } = 1f;

        /// <summary>Abre a saída de som. Devolve false (e loga e fala, uma vez) se não deu.</summary>
        public static bool Iniciar()
        {
            if (_saida != null)
                return true;
            if (_falhou)
                return false;

            try
            {
                _mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(TaxaDeAmostragem, 2))
                {
                    // Sem isso a saída para quando não tem bipe tocando.
                    ReadFully = true,
                };
                // Latência baixa: um bipe de radar atrasado engana mais do que ajuda.
                _saida = new WaveOutEvent { DesiredLatency = 80 };
                _saida.Init(_mixer);
                _saida.Play();
                Log.Info("Saída dos tons aberta.");
                return true;
            }
            catch (Exception ex)
            {
                _falhou = true;
                Log.Erro("Não deu pra abrir a saída de som dos tons.", ex);
                Fala.Pedir(Texto.De("Os tons do mod não vão tocar. Veja o log."), PrioridadeDaFala.Critica);
                Encerrar();
                return false;
            }
        }

        /// <summary>
        /// Dá outra chance à saída de som depois de uma falha (ex.: o fone foi
        /// ligado agora). Chame quando o jogador pedir um som. Se falhar, avisa de novo.
        /// </summary>
        public static bool TentarDeNovo()
        {
            _falhou = false;
            return Iniciar();
        }

        /// <summary>Toca um tom reto, igual nos dois lados do fone.</summary>
        /// <param name="frequencia">Em Hz.</param>
        /// <param name="duracaoMs">Duração do tom.</param>
        /// <param name="volume">De 0 a 1.</param>
        public static void Tocar(float frequencia, int duracaoMs, FormaDeOnda onda, float volume)
        {
            var gerador = new SignalGenerator(TaxaDeAmostragem, 1)
            {
                Type = TipoNoNAudio(onda),
                Frequency = frequencia,
                Gain = Numeros.Limitar01(volume),
            };

            Misturar(new MonoToStereoSampleProvider(gerador.Take(TimeSpan.FromMilliseconds(duracaoMs))));
        }

        /// <summary>Toca um bipe com nota que desliza, lado do fone e atraso.</summary>
        public static void Tocar(Tom tom)
        {
            if (tom.Duracao > 0f && tom.Frequencia > 0f)
                Misturar(new GeradorDeTom(tom, TaxaDeAmostragem));
        }

        /// <summary>Toca um sino: várias notas juntas que vão sumindo.</summary>
        public static void Tocar(TomDeSino tom)
        {
            if (tom.Duracao > 0f && tom.Nota > 0f && tom.Parciais != null)
                Misturar(new GeradorDeSino(tom, VolumeGeral, TaxaDeAmostragem));
        }

        /// <summary>Põe um som pra tocar junto com os que já estão tocando.</summary>
        private static void Misturar(ISampleProvider som)
        {
            if (!Iniciar())
                return;

            try
            {
                _mixer.AddMixerInput(som);
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao tocar um tom.", ex);
            }
        }

        private static SignalGeneratorType TipoNoNAudio(FormaDeOnda onda)
        {
            switch (onda)
            {
                case FormaDeOnda.Triangulo:
                    return SignalGeneratorType.Triangle;
                case FormaDeOnda.Quadrada:
                    return SignalGeneratorType.Square;
                case FormaDeOnda.DenteDeSerra:
                    return SignalGeneratorType.SawTooth;
                default:
                    return SignalGeneratorType.Sin;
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

        /// <summary>
        /// Gera um bipe estéreo amostra por amostra. A nota desliza do começo
        /// ao fim em escala exponencial (soa como subir ou descer o tom), e as
        /// pontas têm uma rampa curta pra não estalar.
        /// </summary>
        private sealed class GeradorDeTom : ISampleProvider
        {
            private const float Rampa = 0.006f; // segundos

            private readonly Tom _tom;
            private readonly float _ganho;
            private readonly float _ganhoEsquerda;
            private readonly float _ganhoDireita;
            private readonly int _amostrasDeAtraso;
            private readonly int _amostrasDoTom;
            private readonly int _amostrasDaRampa;
            private readonly double _razaoDeFrequencia;
            private int _posicao;
            private double _fase; // de 0 a 1

            public GeradorDeTom(Tom tom, int taxa)
            {
                _tom = tom;
                WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(taxa, 2);
                _ganho = Numeros.Limitar01(tom.Volume) * Numeros.Limitar01(VolumeGeral);

                // Pan de potência constante: o meio não fica mais baixo que os lados.
                double angulo = (Numeros.Limitar(tom.Lado, -1f, 1f) + 1.0) * Math.PI / 4.0;
                _ganhoEsquerda = (float)Math.Cos(angulo);
                _ganhoDireita = (float)Math.Sin(angulo);

                _amostrasDeAtraso = (int)(Math.Max(0f, tom.Atraso) * taxa);
                _amostrasDoTom = Math.Max(1, (int)(tom.Duracao * taxa));
                _amostrasDaRampa = Math.Max(1, Math.Min(_amostrasDoTom / 2, (int)(Rampa * taxa)));

                float final = tom.FrequenciaFinal > 0f ? tom.FrequenciaFinal : tom.Frequencia;
                _razaoDeFrequencia = final / tom.Frequencia;
            }

            public WaveFormat WaveFormat { get; }

            public int Read(float[] buffer, int offset, int count)
            {
                int quadros = count / 2;
                int total = _amostrasDeAtraso + _amostrasDoTom;
                int escritos = 0;

                while (escritos < quadros && _posicao < total)
                {
                    float amostra = 0f;
                    int noTom = _posicao - _amostrasDeAtraso;
                    if (noTom >= 0)
                    {
                        double progresso = (double)noTom / _amostrasDoTom;
                        double frequencia = _tom.Frequencia * Math.Pow(_razaoDeFrequencia, progresso);
                        _fase += frequencia / WaveFormat.SampleRate;
                        _fase -= Math.Floor(_fase);

                        float envelope = 1f;
                        if (noTom < _amostrasDaRampa)
                            envelope = (float)noTom / _amostrasDaRampa;
                        else if (_amostrasDoTom - noTom < _amostrasDaRampa)
                            envelope = (float)(_amostrasDoTom - noTom) / _amostrasDaRampa;

                        amostra = Onda(_tom.Onda, _fase) * envelope * _ganho;
                    }

                    buffer[offset + escritos * 2] = amostra * _ganhoEsquerda;
                    buffer[offset + escritos * 2 + 1] = amostra * _ganhoDireita;
                    escritos++;
                    _posicao++;
                }

                // Devolver menos que o pedido faz o mixer tirar este bipe da lista.
                return escritos * 2;
            }

            private static float Onda(FormaDeOnda forma, double fase)
            {
                switch (forma)
                {
                    case FormaDeOnda.Triangulo:
                        return (float)(fase < 0.5 ? 4.0 * fase - 1.0 : 3.0 - 4.0 * fase);
                    case FormaDeOnda.Quadrada:
                        return fase < 0.5 ? 0.7f : -0.7f; // mais baixa: quadrada soa mais alta que seno
                    case FormaDeOnda.DenteDeSerra:
                        return (float)(2.0 * fase - 1.0) * 0.8f;
                    default:
                        return (float)Math.Sin(2.0 * Math.PI * fase);
                }
            }
        }
    }
}

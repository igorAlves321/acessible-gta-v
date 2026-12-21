using System;
using System.Collections.Generic;

namespace Simulador
{
    /// <summary>O tempo do mundo falso, em milissegundos. Anda um frame por vez.</summary>
    public static class Tempo
    {
        public const int Frame = 33;
        public static int Agora { get; private set; }
        public static void Andar(int ms) => Agora += ms;
        public static void Zerar() => Agora = 0;
    }

    /// <summary>Algo que o jogador simulado ouviu: fala do mod, tom ou som.</summary>
    public sealed class Ouvida
    {
        public int Quando;
        public string Texto;
        public bool Cortada;
        public bool EhTom;
        public float Frequencia;
        public float Lado;
        public string Som;
    }

    /// <summary>
    /// O leitor de tela e os fones do jogador simulado. Uma fala dura o tempo de
    /// ler (NVDA rápido, uns 18 caracteres por segundo); se outra interrompe,
    /// a primeira fica marcada como cortada.
    /// </summary>
    public static class Ouvido
    {
        private const double CaracteresPorSegundo = 18.0;

        public static readonly List<Ouvida> Tudo = new List<Ouvida>();
        private static Ouvida _falando;
        private static int _fimDaFala;

        public static event Action<Ouvida> AoOuvir;

        public static bool LeitorFalando => _falando != null && Tempo.Agora < _fimDaFala;

        public static void Falar(string texto, bool interromper)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;
            int duracao = (int)(texto.Length / CaracteresPorSegundo * 1000) + 150;
            int inicio = Tempo.Agora;
            if (LeitorFalando)
            {
                if (interromper) _falando.Cortada = true;
                else inicio = _fimDaFala; // o NVDA enfileira
            }

            var o = new Ouvida { Quando = inicio, Texto = texto };
            Tudo.Add(o);
            _falando = o;
            _fimDaFala = inicio + duracao;
            AoOuvir?.Invoke(o);
        }

        public static void Silenciar()
        {
            if (LeitorFalando) _falando.Cortada = true;
            _falando = null;
        }

        public static void Tom(float frequencia, float lado, int duracaoMs)
        {
            var o = new Ouvida { Quando = Tempo.Agora, EhTom = true, Frequencia = frequencia, Lado = lado };
            Tudo.Add(o);
            AoOuvir?.Invoke(o);
        }

        public static void Som(string nome)
        {
            var o = new Ouvida { Quando = Tempo.Agora, Som = nome };
            Tudo.Add(o);
            AoOuvir?.Invoke(o);
        }

        public static void Limpar()
        {
            Tudo.Clear();
            _falando = null;
            _fimDaFala = 0;
        }
    }
}

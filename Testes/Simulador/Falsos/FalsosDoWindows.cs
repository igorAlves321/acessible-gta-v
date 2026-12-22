// O que, no jogo, sai pelo Windows (leitor de tela, som) e o relógio: aqui vão
// pro ouvido do jogador simulado e pro tempo de mentira.
using Simulador;

namespace GtaAcessivel
{
    /// <summary>No lugar do Tolk.dll: o texto vai pro ouvido do jogador simulado.</summary>
    internal static class Tolk
    {
        public static void Carregar() { }
        public static void Descarregar() { }
        public static void TentarSapi(bool tentar) { }
        public static bool Falar(string texto, bool interromper) { Ouvido.Falar(texto, interromper); return true; }
        public static bool EstaFalando() => Ouvido.LeitorFalando;
        public static bool Silenciar() { Ouvido.Silenciar(); return true; }
        public static string DetectarLeitor() => "NVDA (simulado)";
    }

    public enum FormaDeOnda
    {
        Seno,
        Triangulo,
        Quadrada,
        DenteDeSerra,
    }

    /// <summary>Igual ao Tom de Core/Tons.cs.</summary>
    public struct Tom
    {
        public float Frequencia;
        public float FrequenciaFinal;
        public float Duracao;
        public float Volume;
        public float Lado;
        public float Atraso;
        public FormaDeOnda Onda;
    }

    /// <summary>No lugar dos tons gerados: o jogador simulado "ouve" a nota e o lado.</summary>
    public static class Tons
    {
        public static bool Ativo => true;
        public static float VolumeGeral { get; set; } = 1f;
        public static bool Iniciar() => true;
        public static bool TentarDeNovo() => true;
        public static void Tocar(float frequencia, int duracaoMs, FormaDeOnda onda, float volume) =>
            Ouvido.Tom(frequencia, 0f, duracaoMs);
        public static void Tocar(Tom tom)
        {
            if (tom.Duracao > 0f && tom.Frequencia > 0f)
                Ouvido.Tom(tom.Frequencia, tom.Lado, (int)(tom.Duracao * 1000));
        }
        public static void Tocar(TomDeSino tom)
        {
            if (tom.Duracao > 0f && tom.Parciais != null)
                Ouvido.Tom(tom.Parciais[tom.Parciais.Length - 1].Frequencia * tom.Nota, tom.Lado, (int)(tom.Duracao * 1000));
        }
        public static void Encerrar() { }
    }

    /// <summary>No lugar dos .wav: o jogador simulado ouve o nome do som.</summary>
    public static class Sons
    {
        public static string Pasta => System.IO.Path.Combine(Caminhos.PastaDoMod, "sons");
        public static void Tocar(string nome, float volume = 1f) => Ouvido.Som(nome);
        public static void PararTodos() { }
    }

    /// <summary>No lugar da voz gravada: o jogador simulado ouve o nome do arquivo, como um som.</summary>
    public static class VozGravada
    {
        // As gravações de verdade duram 4 segundos em média.
        private const int DuracaoMs = 4000;

        private static int _ate;

        public static bool Tocando => Tempo.Agora < _ate;

        public static bool Tocar(string arquivo, float volume = 1f)
        {
            _ate = Tempo.Agora + DuracaoMs;
            Ouvido.Som("voz gravada " + System.IO.Path.GetFileNameWithoutExtension(arquivo));
            return true;
        }

        public static void Pausar() { }
        public static void Continuar() { }
        public static void Parar() => _ate = 0;
    }

    /// <summary>Tempo de mentira: anda só quando o simulador manda.</summary>
    public static class Relogio
    {
        public static int Agora => Tempo.Agora;
    }
}

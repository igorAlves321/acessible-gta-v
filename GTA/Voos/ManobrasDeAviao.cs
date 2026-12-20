using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O que todo avião que o mod leva faz igual em volta de uma pista: por onde
    /// sobe depois de decolar, de onde começa a entrar no pouso e o pouso em si.
    /// Usado pelo voo do menu (VooDeAviao) e pelo piloto automático (PilotoDeAviao).
    /// </summary>
    internal static class ManobrasDeAviao
    {
        /// <summary>Onde o avião começa a correr: um pouco depois da cabeceira, pra não nascer nem parar na grama.</summary>
        public const float PartidaDepoisDaCabeceira = 30f;

        /// <summary>Acima disso do chão, em metros, a decolagem terminou e o avião já pode virar pro destino.</summary>
        public const float AlturaDeDecolado = 60f;

        /// <summary>Tempo pra sair do chão depois de começar a correr.</summary>
        public const int LimiteDaDecolagemMs = 60000;

        /// <summary>Tempo de uma tentativa de pouso, da aproximação até parar.</summary>
        public const int LimiteDoPousoMs = 150000;

        public const int TentativasDePouso = 3;

        /// <summary>A essa distância da aproximação, em metros, o avião passa pra tarefa de pouso do jogo.</summary>
        public const float ComecaOPouso = 2000f;

        /// <summary>Quanto seguir reto depois do fim da pista, subindo, antes de virar.</summary>
        private const float DistanciaDaSubida = 2000f;

        /// <summary>Quanto antes da cabeceira o avião se alinha com a pista, pra entrar reto no pouso.</summary>
        private const float DistanciaDaAproximacao = 4000f;

        /// <summary>O ponto, depois do fim da pista, até onde o avião sobe reto.</summary>
        public static Vector3 PontoDeSubida(Pista saida) => saida.Fim + saida.Rumo * DistanciaDaSubida;

        /// <summary>O ponto, antes da cabeceira, alinhado com a pista, de onde o pouso começa.</summary>
        public static Vector3 PontoDeAproximacao(Pista pouso) => pouso.Inicio - pouso.Rumo * DistanciaDaAproximacao;

        /// <summary>Já está perto o bastante da aproximação pra dar a tarefa de pouso.</summary>
        public static bool HoraDePousar(Vector3 aviao, Pista pouso) =>
            Geometria.Distancia2D(aviao, PontoDeAproximacao(pouso)) <= ComecaOPouso;

        /// <summary>A tarefa de pouso do próprio jogo, do início pro fim da pista.</summary>
        public static void Pousar(Ped piloto, Vehicle aviao, Pista pouso)
        {
            Vector3 inicio = pouso.Inicio;
            Vector3 fim = pouso.Fim;
            RegistrarEntrada(aviao, pouso);
            Function.Call(Hash.TASK_PLANE_LAND, piloto, aviao, inicio.X, inicio.Y, inicio.Z, fim.X, fim.Y, fim.Z);
        }

        /// <summary>
        /// Uma linha por pouso: o quanto o avião chegou fora do eixo da pista. O voo até
        /// a aproximação não pede precisão ao jogo; se o avião chegar torto com
        /// frequência, é sinal de que deveria pedir.
        /// </summary>
        private static void RegistrarEntrada(Vehicle aviao, Pista pouso)
        {
            Vector3 posicao = aviao.Position;
            float deLado = Vector3.Dot(Geometria.SemAltura(posicao - pouso.Inicio), Geometria.ADireitaDe(pouso.Rumo));
            float graus = Geometria.GrausPraDireita(pouso.Rumo, Geometria.DirecaoNoChao(aviao.ForwardVector));
            Log.Info("Pouso em " + pouso.Nome + ": a " + Geometria.Distancia2D(posicao, PontoDeAproximacao(pouso)).ToString("F0")
                + " m da aproximação, " + deLado.ToString("F0") + " m do eixo (positivo = à direita), "
                + graus.ToString("F0") + " graus do rumo da pista (positivo = à direita), "
                + (posicao.Z - pouso.Inicio.Z).ToString("F0") + " m acima da cabeceira.");
        }
    }
}

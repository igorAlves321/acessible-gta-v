using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe quem está na frente numa perseguição ou corrida, e quando o alvo
    /// está escapando. Só diz quando muda.
    /// </summary>
    internal sealed class PosicaoNaPerseguicao
    {
        /// <summary>Tem que passar isso do outro pra contar, senão lado a lado vira um vai e vem de avisos.</summary>
        private const float MetrosPraContarComoNaFrente = 6f;

        /// <summary>Mais longe que isso, uma curva já confunde quem está na frente.</summary>
        private const float DistanciaPraComparar = 80f;

        private const float DistanciaDeEscapando = 120f;
        private const float DistanciaDeAlcancado = 70f;
        private const int DuracaoPraAcreditarMs = 1000;

        private readonly Persistencia _trocou = new Persistencia();
        private bool _escapando;

        public bool EstouNaFrente { get; private set; }

        public void Reiniciar()
        {
            _trocou.Zerar();
            _escapando = false;
            EstouNaFrente = false;
        }

        /// <summary>O que mudou, pronto pra falar, ou null.</summary>
        public string Atualizar(Vehicle meu, Vehicle alvo, int agora)
        {
            float distancia = Geometria.Distancia2D(meu.Position, alvo.Position);
            return MudancaDeDistancia(distancia) ?? MudancaDeOrdem(meu, alvo, distancia, agora);
        }

        private string MudancaDeDistancia(float distancia)
        {
            if (!_escapando && distancia > DistanciaDeEscapando)
            {
                _escapando = true;
                return Texto.De("Ele está escapando. {0}.", TextoDeDistancia.Metros(distancia));
            }

            if (_escapando && distancia < DistanciaDeAlcancado)
            {
                _escapando = false;
                return Texto.De("Alcançando. {0}.", TextoDeDistancia.Metros(distancia));
            }

            return null;
        }

        private string MudancaDeOrdem(Vehicle meu, Vehicle alvo, float distancia, int agora)
        {
            if (distancia > DistanciaPraComparar)
            {
                _trocou.Zerar();
                return null;
            }

            // Quantos metros estou adiante dele, no rumo em que ele anda.
            Vector3 ateMim = Geometria.SemAltura(meu.Position - alvo.Position);
            float vantagem = Vector3.Dot(Geometria.DirecaoNoChao(alvo.ForwardVector), ateMim);
            bool mudou = EstouNaFrente ? vantagem < -MetrosPraContarComoNaFrente : vantagem > MetrosPraContarComoNaFrente;
            if (!_trocou.Durou(mudou, agora, DuracaoPraAcreditarMs))
                return null;

            _trocou.Zerar();
            EstouNaFrente = !EstouNaFrente;
            return EstouNaFrente ? Texto.De("Você passou na frente.") : Texto.De("Ele passou na frente.");
        }
    }
}

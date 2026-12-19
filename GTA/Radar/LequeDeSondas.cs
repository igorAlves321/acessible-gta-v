using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Oito sondas em leque, da esquerda pra direita, pra responder "o que tem
    /// à frente": quanto está livre e onde tem passagem (porta, beco, vão
    /// entre carros).
    ///
    /// Uso: Lancar(), e depois Terminou() a cada tick até dar true.
    /// </summary>
    internal sealed class LequeDeSondas
    {
        private const int Quantidade = 8;
        private const float Alcance = 12f;
        private const float RaioDaSonda = 0.35f;
        private const int EsperaMaximaMs = 700;

        private readonly Sonda[] _sondas = new Sonda[Quantidade];
        private int _lancadoEm;
        private int _lancadoEmTempoDoJogo;

        /// <summary>Tem um leque lançado esperando as respostas do jogo.</summary>
        public bool Ativo { get; private set; }

        public LequeDeSondas()
        {
            for (int i = 0; i < Quantidade; i++)
                _sondas[i] = new Sonda();
        }

        public void Lancar(Ped jogador, int agora)
        {
            Vector3 peito = Corpo.Peito(jogador);
            Vector3 frente = Geometria.DirecaoNoChao(jogador.ForwardVector);
            Vector3 direita = Geometria.ADireitaDe(frente);

            Ativo = true;
            _lancadoEm = agora;
            _lancadoEmTempoDoJogo = Game.GameTime;

            for (int i = 0; i < Quantidade; i++)
            {
                double angulo = Angulo(i) * Math.PI / 180.0;
                Vector3 direcao = frente * (float)Math.Cos(angulo) + direita * (float)Math.Sin(angulo);

                _sondas[i].Zerar();
                _sondas[i].Lancar(peito, direcao, Alcance, RaioDaSonda, Sonda.CamadasDeParede, jogador);
            }
        }

        /// <summary>True quando todas as sondas responderam, ou quando a espera acabou.</summary>
        public bool Terminou(int agora)
        {
            bool faltando = false;
            foreach (Sonda sonda in _sondas)
            {
                sonda.Recolher();
                faltando |= sonda.Aguardando;
            }

            if (faltando && agora - _lancadoEm < EsperaMaximaMs)
                return false;

            Ativo = false;
            return true;
        }

        /// <summary>O que o leque viu, em palavras, ou null se o jogo não respondeu nenhuma sonda.</summary>
        public string Descrever(float alturaDosPes)
        {
            var distancias = new float[Quantidade];
            bool algumaRespondeu = false;

            for (int i = 0; i < Quantidade; i++)
            {
                Sonda sonda = _sondas[i];
                bool respondeu = sonda.LidaEm != 0 && sonda.LidaEm >= _lancadoEmTempoDoJogo;
                algumaRespondeu |= respondeu;
                distancias[i] = respondeu && sonda.BateuEmObstaculo(alturaDosPes) ? sonda.Distancia : Alcance;
            }

            return algumaRespondeu ? DescreverFrente(distancias) + DescreverPassagens(distancias) + "." : null;
        }

        private static string DescreverFrente(float[] distancias)
        {
            // Frente = o melhor dos dois raios do meio.
            float livre = Math.Max(distancias[3], distancias[4]);
            if (livre >= Alcance - 0.5f)
                return Texto.De("Livre à frente por mais de {0} metros", (int)Alcance);
            if (livre > 4f)
                return Texto.De("Livre à frente por {0}", TextoDeDistancia.Metros(livre));
            return Texto.De("Bloqueado à frente, {0}", TextoDeDistancia.Metros(livre));
        }

        /// <summary>
        /// Passagem: um raio que vai bem mais longe que um vizinho que bate
        /// perto. É o jeito de achar porta, beco ou vão entre dois carros.
        /// Fala no máximo duas.
        /// </summary>
        private static string DescreverPassagens(float[] distancias)
        {
            string texto = string.Empty;
            int contadas = 0;

            for (int i = 0; i < Quantidade && contadas < 2; i++)
            {
                bool ehOMeio = i == 3 || i == 4;
                if (ehOMeio)
                    continue;

                float vizinhoDaEsquerda = i > 0 ? distancias[i - 1] : float.MaxValue;
                float vizinhoDaDireita = i < Quantidade - 1 ? distancias[i + 1] : float.MaxValue;
                float vizinhoMaisPerto = Math.Min(vizinhoDaEsquerda, vizinhoDaDireita);

                if (vizinhoMaisPerto <= 4f && distancias[i] - vizinhoMaisPerto >= 3f)
                {
                    texto += ". " + Texto.De("Passagem {0}, {1}", Direcao(i), TextoDeDistancia.Metros(vizinhoMaisPerto));
                    contadas++;
                }
            }

            return texto;
        }

        /// <summary>De -90 (esquerda) a 90 graus (direita), espaçados por igual.</summary>
        private static double Angulo(int i) => -90.0 + i * (180.0 / (Quantidade - 1));

        private static string Direcao(int i)
        {
            double angulo = Angulo(i);
            if (angulo <= -60) return Texto.De("à esquerda");
            if (angulo < -20) return Texto.De("na diagonal esquerda");
            if (angulo >= 60) return Texto.De("à direita");
            if (angulo > 20) return Texto.De("na diagonal direita");
            return Texto.De("à frente");
        }
    }
}

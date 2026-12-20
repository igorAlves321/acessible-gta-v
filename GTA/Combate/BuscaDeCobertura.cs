using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Procura onde se proteger de um inimigo: sondas em roda, na altura da
    /// cintura, acham paredes, muretas e carros, e vale o lugar colado numa
    /// delas que deixa o inimigo do outro lado.
    ///
    /// Uso: Lancar(), e depois Terminou() a cada frame até dar true. Aí
    /// TentarAchar() diz o lugar mais perto do jogador.
    /// </summary>
    internal sealed class BuscaDeCobertura
    {
        // De 30 em 30 graus: uma mureta de 2 metros a 5 metros de distância ainda é pega.
        private const int Quantidade = 12;
        private const float Alcance = 12f; // metros
        private const float RaioDaSonda = 0.25f;

        // Abaixo do peito: pega mureta e capô de carro, que já protegem agachado.
        private const float AlturaDaSonda = 0.7f; // metros acima dos pés

        /// <summary>Onde o jogador ficaria: um passo antes da parede, do lado dele.</summary>
        private const float AfastamentoDaParede = 0.6f; // metros

        // Cosseno de uns 70 graus: o inimigo tem que estar atrás da parede, não de lado pra ela.
        private const float ProtecaoMinima = 0.35f;

        /// <summary>Inimigo colado na parede vê o jogador por cima ou pelo lado dela.</summary>
        private const float InimigoLongeDaParede = 3f; // metros

        private const int EsperaMaximaMs = 700;

        // Sem isso o carro do mundo não contaria, e ele é a proteção mais comum na rua.
        private const IntersectFlags Camadas = Sonda.CamadasDeParede | IntersectFlags.Vehicles;

        private readonly Sonda[] _sondas = new Sonda[Quantidade];
        private Vector3 _inimigo;
        private float _alturaDosPes;
        private int _lancadaEm;
        private int _lancadaEmTempoDoJogo;

        /// <summary>Tem sondas lançadas esperando as respostas do jogo.</summary>
        public bool Ativa { get; private set; }

        public BuscaDeCobertura()
        {
            for (int i = 0; i < Quantidade; i++)
                _sondas[i] = new Sonda();
        }

        /// <param name="inimigo">De quem se proteger.</param>
        /// <param name="agora">Relogio.Agora.</param>
        public void Lancar(Ped jogador, Vector3 inimigo, int agora)
        {
            _inimigo = inimigo;
            _alturaDosPes = Corpo.AlturaDosPes(jogador);
            _lancadaEm = agora;
            _lancadaEmTempoDoJogo = Game.GameTime;
            Ativa = true;

            Vector3 origem = Corpo.NaAltura(jogador, AlturaDaSonda);
            for (int i = 0; i < Quantidade; i++)
            {
                double angulo = 2.0 * Math.PI * i / Quantidade;
                var direcao = new Vector3((float)Math.Cos(angulo), (float)Math.Sin(angulo), 0f);

                _sondas[i].Zerar();
                _sondas[i].Lancar(origem, direcao, Alcance, RaioDaSonda, Camadas, jogador);
            }
        }

        /// <summary>Recolhe as respostas. Chame todo frame: o jogo descarta o pedido que passa um frame sem ser conferido.</summary>
        public bool Terminou(int agora)
        {
            bool faltando = false;
            foreach (Sonda sonda in _sondas)
            {
                sonda.Recolher();
                faltando |= sonda.Aguardando;
            }

            if (faltando && agora - _lancadaEm < EsperaMaximaMs)
                return false;

            Ativa = false;
            return true;
        }

        /// <summary>O lugar protegido mais perto do jogador. False se nenhuma sonda achou um.</summary>
        public bool TentarAchar(Vector3 jogador, out Vector3 lugar)
        {
            lugar = Vector3.Zero;
            float maisPerto = float.MaxValue;

            foreach (Sonda sonda in _sondas)
            {
                bool respondeuAgora = sonda.LidaEm != 0 && sonda.LidaEm >= _lancadaEmTempoDoJogo;
                if (!respondeuAgora || !sonda.BateuEmObstaculo(_alturaDosPes))
                    continue;

                Vector3 candidato = LugarColadoNa(sonda);
                if (!Protege(candidato, Geometria.DirecaoNoChao(sonda.NormalDaBatida)))
                    continue;

                float distancia = Geometria.Distancia2D(jogador, candidato);
                if (distancia < maisPerto)
                {
                    maisPerto = distancia;
                    lugar = candidato;
                }
            }

            return maisPerto < float.MaxValue;
        }

        private Vector3 LugarColadoNa(Sonda sonda)
        {
            Vector3 frenteDaParede = sonda.PontoDaBatida + Geometria.DirecaoNoChao(sonda.NormalDaBatida) * AfastamentoDaParede;
            return new Vector3(frenteDaParede.X, frenteDaParede.Y, _alturaDosPes);
        }

        /// <summary>A parede fica entre o lugar e o inimigo: ele está do lado de lá, pra onde a parede não está virada.</summary>
        private bool Protege(Vector3 lugar, Vector3 frenteDaParede)
        {
            Vector3 ateOInimigo = _inimigo - lugar;
            if (Geometria.SemAltura(ateOInimigo).Length() < AfastamentoDaParede + InimigoLongeDaParede)
                return false;

            return Vector3.Dot(frenteDaParede, Geometria.DirecaoNoChao(ateOInimigo)) <= -ProtecaoMinima;
        }
    }
}

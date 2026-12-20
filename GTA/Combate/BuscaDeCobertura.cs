using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Primeira etapa da cobertura: sondas em roda, na altura da cintura, acham
    /// paredes, muretas e carros, e cada batida vira um lugar candidato, colado
    /// nela e com o inimigo do outro lado. Se o lugar esconde mesmo, quem diz é
    /// a ConfirmacaoDeCobertura.
    ///
    /// Uso: Lancar(), depois Terminou() a cada frame até dar true, e Candidatos().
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
        public const IntersectFlags Camadas = Sonda.CamadasDeParede | IntersectFlags.Vehicles;

        private readonly GrupoDeSondas _roda = new GrupoDeSondas(Quantidade, EsperaMaximaMs);
        private Vector3 _jogador;
        private Vector3 _inimigo;

        /// <summary>Tem sondas lançadas esperando as respostas do jogo.</summary>
        public bool Ativa => _roda.Ativo;

        /// <summary>Altura do chão debaixo do jogador no lançamento.</summary>
        public float AlturaDosPes { get; private set; }

        /// <param name="inimigo">De quem se proteger.</param>
        /// <param name="agora">Relogio.Agora.</param>
        public void Lancar(Ped jogador, Vector3 inimigo, int agora)
        {
            _jogador = jogador.Position;
            _inimigo = inimigo;
            AlturaDosPes = Corpo.AlturaDosPes(jogador);
            _roda.Comecar(agora);

            Vector3 origem = Corpo.NaAltura(jogador, AlturaDaSonda);
            for (int i = 0; i < Quantidade; i++)
            {
                double angulo = 2.0 * Math.PI * i / Quantidade;
                var direcao = new Vector3((float)Math.Cos(angulo), (float)Math.Sin(angulo), 0f);
                _roda.Sondas[i].Lancar(origem, direcao, Alcance, RaioDaSonda, Camadas, jogador);
            }
        }

        public bool Terminou(int agora) => _roda.Terminou(agora);

        /// <summary>Os lugares com o inimigo do outro lado da parede, do mais perto do jogador pro mais longe.</summary>
        public List<Vector3> Candidatos(int maximo)
        {
            var lugares = new List<Vector3>();
            for (int i = 0; i < Quantidade; i++)
            {
                if (!_roda.Bateu(i, AlturaDosPes))
                    continue;

                Sonda sonda = _roda.Sondas[i];
                Vector3 frenteDaParede = Geometria.DirecaoNoChao(sonda.NormalDaBatida);
                Vector3 lugar = sonda.PontoDaBatida + frenteDaParede * AfastamentoDaParede;
                lugar.Z = AlturaDosPes;
                if (InimigoDoOutroLado(lugar, frenteDaParede))
                    lugares.Add(lugar);
            }

            return lugares
                .OrderBy(lugar => Geometria.Distancia2D(_jogador, lugar))
                .Take(maximo)
                .ToList();
        }

        /// <summary>O inimigo está do lado pra onde a parede não está virada, e não colado nela.</summary>
        private bool InimigoDoOutroLado(Vector3 lugar, Vector3 frenteDaParede)
        {
            Vector3 ateOInimigo = _inimigo - lugar;
            if (Geometria.SemAltura(ateOInimigo).Length() < AfastamentoDaParede + InimigoLongeDaParede)
                return false;

            return Vector3.Dot(frenteDaParede, Geometria.DirecaoNoChao(ateOInimigo)) <= -ProtecaoMinima;
        }
    }
}

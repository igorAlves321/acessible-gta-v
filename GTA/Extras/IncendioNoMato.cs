using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Um incêndio no mato: os focos que o mod acendeu, como ele cresce a partir
    /// deles e como se apaga. Chão que já queimou não volta a pegar fogo. Quando
    /// e se ele começa fica com o IncendiosFlorestais.
    /// </summary>
    public sealed class IncendioNoMato
    {
        /// <summary>Até onde o fogo chega, contando do primeiro foco, em metros.</summary>
        public const float RaioMaximo = 25f;

        // Limite pra não pesar o jogo; o jogo tem poucas vagas de fogo pra tudo.
        private const int MaximoDeFocos = 20;

        // Fogo que o próprio jogo espalha em volta de cada foco, pra parecer mato queimando.
        private const int FilhosPorFoco = 3;

        private const float PassoMinimo = 4f;
        private const float PassoMaximo = 7f;
        private const float FocosJuntos = 3f;
        private const int TentativasPorPasso = 4;

        // O primeiro foco é o centro: dele, qualquer direção é pra fora.
        private const float NoCentro = 0.1f;

        /// <summary>Foco novo nunca nasce mais perto do jogador que isso, em metros.</summary>
        private const float LongeDoJogador = 8f;

        // Onde procurar se o foco ainda queima. Menor que FocosJuntos, pra um foco não responder pelo vizinho.
        private const float RaioDoFoco = 2.5f;

        // O jogo leva um tempo pra contar o fogo recém-acendido.
        private const int TempoPraAcenderMs = 3000;

        // Os filhos do jogo podem passar um pouco do raio.
        private const float MargemDaLimpeza = 15f;

        // O que START_SCRIPT_FIRE devolve quando não acende, por exemplo sem vaga de fogo no jogo.
        private const int FogoNaoCriado = 0;

        private sealed class Foco
        {
            public int Fogo;
            public Vector3 Posicao;
            public int AcesoEm;
            public bool Apagado;
        }

        private readonly List<Foco> _focos = new List<Foco>();
        private readonly Random _sorte;

        private IncendioNoMato(Vector3 centro, int agora, Random sorte)
        {
            Centro = centro;
            ComecouEm = agora;
            _sorte = sorte;
            Acender(centro, agora);
        }

        public Vector3 Centro { get; }

        public int ComecouEm { get; }

        /// <summary>O jogo mostrou que algum foco pegou de verdade.</summary>
        public bool Confirmado { get; private set; }

        public int FocosQueimando => _focos.Count(f => !f.Apagado);

        public bool Acabou => FocosQueimando == 0;

        /// <param name="chao">Um ponto já aprovado pelo LugarDeIncendio.</param>
        public static IncendioNoMato Comecar(Vector3 chao, int agora, Random sorte) => new IncendioNoMato(chao, agora, sorte);

        /// <summary>Marca como apagado o foco que o jogador, a chuva ou o tempo apagaram.</summary>
        public void ConferirApagados(int agora)
        {
            foreach (Foco foco in _focos)
            {
                if (foco.Apagado || agora - foco.AcesoEm < TempoPraAcenderMs)
                    continue;

                if (Queimando(foco.Posicao))
                    Confirmado = true;
                else
                    Apagar(foco);
            }
        }

        /// <summary>Acende um foco novo perto de um que ainda queima, pra fora, se couber.</summary>
        public void Espalhar(Vector3 jogador, int agora)
        {
            List<Foco> acesos = _focos.FindAll(f => !f.Apagado);
            if (acesos.Count == 0 || acesos.Count >= MaximoDeFocos)
                return;

            for (int i = 0; i < TentativasPorPasso; i++)
            {
                Vector3 ponto = PassoPraFora(acesos[_sorte.Next(acesos.Count)].Posicao);
                if (CabeFocoEm(ponto, jogador) && LugarDeIncendio.TentarChao(ponto, out Vector3 chao))
                {
                    Acender(chao, agora);
                    return;
                }
            }
        }

        /// <summary>Apaga o foco mais antigo que ainda queima. O incêndio morre de onde nasceu.</summary>
        public void ApagarUmFoco()
        {
            Foco maisAntigo = _focos.FirstOrDefault(f => !f.Apagado);
            if (maisAntigo != null)
                Apagar(maisAntigo);
        }

        /// <summary>Apaga tudo, inclusive o fogo que o jogo espalhou em volta dos focos.</summary>
        public void ApagarTudo()
        {
            foreach (Foco foco in _focos)
            {
                if (!foco.Apagado)
                    Limpeza.Tentar("um foco do incêndio", () => Apagar(foco));
            }

            // STOP_FIRE_IN_RANGE apaga todo fogo no raio, inclusive o que não é do mod (carro em chamas,
            // molotov). É o preço de garantir que os filhos que o jogo espalhou também sumam.
            Function.Call(Hash.STOP_FIRE_IN_RANGE, Centro.X, Centro.Y, Centro.Z, RaioMaximo + MargemDaLimpeza);
        }

        /// <summary>O foco aceso mais perto do ponto, ou o centro se nenhum queima.</summary>
        public Vector3 FocoMaisPerto(Vector3 de)
        {
            Foco perto = _focos.Where(f => !f.Apagado).OrderBy(f => f.Posicao.DistanceTo(de)).FirstOrDefault();
            return perto?.Posicao ?? Centro;
        }

        private void Acender(Vector3 chao, int agora)
        {
            int fogo = Function.Call<int>(Hash.START_SCRIPT_FIRE, chao.X, chao.Y, chao.Z, FilhosPorFoco, false);
            if (fogo == FogoNaoCriado)
            {
                Log.Info("O jogo não criou o foco de incêndio em " + chao + ".");
                return;
            }

            _focos.Add(new Foco { Fogo = fogo, Posicao = chao, AcesoEm = agora });
        }

        private static void Apagar(Foco foco)
        {
            foco.Apagado = true;
            Function.Call(Hash.REMOVE_SCRIPT_FIRE, foco.Fogo);

            // Leva junto os filhos do foco e, como todo STOP_FIRE_IN_RANGE, qualquer outro fogo nesses metros.
            Function.Call(Hash.STOP_FIRE_IN_RANGE, foco.Posicao.X, foco.Posicao.Y, foco.Posicao.Z, RaioDoFoco);
        }

        /// <summary>Um passo a partir do foco, mais pra longe do centro que pra perto, pra virar uma área e não uma linha.</summary>
        private Vector3 PassoPraFora(Vector3 origem)
        {
            Vector3 praFora = Geometria.SemAltura(origem - Centro);
            double angulo = praFora.Length() < NoCentro
                ? _sorte.NextDouble() * 2 * Math.PI
                : Math.Atan2(praFora.Y, praFora.X) + (_sorte.NextDouble() - 0.5) * Math.PI;
            float passo = PassoMinimo + (float)_sorte.NextDouble() * (PassoMaximo - PassoMinimo);
            return origem + new Vector3((float)Math.Cos(angulo), (float)Math.Sin(angulo), 0f) * passo;
        }

        private bool CabeFocoEm(Vector3 ponto, Vector3 jogador)
        {
            return Geometria.Distancia2D(ponto, Centro) <= RaioMaximo
                && Geometria.Distancia2D(ponto, jogador) >= LongeDoJogador
                && _focos.TrueForAll(f => Geometria.Distancia2D(f.Posicao, ponto) >= FocosJuntos);
        }

        private static bool Queimando(Vector3 posicao)
        {
            return Function.Call<int>(Hash.GET_NUMBER_OF_FIRES_IN_RANGE, posicao.X, posicao.Y, posicao.Z, RaioDoFoco) > 0;
        }
    }
}

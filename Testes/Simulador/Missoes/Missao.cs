using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace Simulador
{
    /// <summary>
    /// Um trecho da missão: as falas antes, o objetivo na tela, o que aparece no
    /// mundo e quando acabou ou falhou. Imita o roteiro do jogo, tirado dos
    /// guias (pasta gta-v-missoes); as palavras são nossas, não as da Rockstar.
    /// </summary>
    public sealed class Etapa
    {
        public string Nome;

        /// <summary>Diálogo em legenda antes do objetivo ("Lamar: Bora, mano.").</summary>
        public List<string> Falas = new List<string>();

        /// <summary>Com os códigos de cor do jogo: "Entre no ~b~carro~s~.". Nulo numa cena.</summary>
        public string Objetivo;

        /// <summary>A caixa de ajuda, com o botão no código do jogo: "Aperte ~INPUT_COVER~ pra se proteger.".</summary>
        public string Ajuda;

        /// <summary>Uma cena: o jogo no controle, só falas, e passa sozinha.</summary>
        public bool Cena;

        /// <summary>Numa cena, o nome interno dela no jogo, pra audiodescrição do mod reconhecer.</summary>
        public string NomeDaCena;

        public Action AoComecar;
        public Func<bool> Concluida;

        /// <summary>O motivo da falha (texto do jogo), ou nulo.</summary>
        public Func<string> Falha;

        /// <summary>Faz o mundo ficar como se o jogador tivesse cumprido (pra seguir o teste depois de um travamento).</summary>
        public Action Pular;

        /// <summary>Tempo de jogo pra cumprir antes de contar como travado.</summary>
        public int LimiteMs = 240000;
    }

    public abstract class Missao
    {
        protected Mundo M => Mundo.Atual;

        public abstract string Nome { get; }

        /// <summary>O que a missão roteirizada simplifica em relação ao jogo de verdade.</summary>
        public virtual string Simplificacoes => "";

        public abstract void Montar();

        public abstract List<Etapa> Etapas();

        // Ajudas pros roteiros

        protected Regiao Lugar(float x, float y, float z, float raio, string rua, string cruzamento, string codigo, string bairro)
        {
            var r = new Regiao { Centro = new Vector3(x, y, z), Raio = raio, Rua = rua, Cruzamento = cruzamento, CodigoDoBairro = codigo, Bairro = bairro };
            M.Regioes.Add(r);
            M.Rotulos[codigo] = bairro;
            return r;
        }

        protected bool Perto(Coisa c, Vector3 p, float raio) => c.Onde.DistanceTo2D(p) <= raio;

        protected bool NoVeiculo(Coisa v) => M.Eu.Veiculo == v;

        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected void Teleportar(Vector3 onde, float rumo)
        {
            if (M.Eu.Veiculo != null) M.Sair(M.Eu);
            M.Eu.Posicao = onde;
            M.Eu.Rumo = rumo;
            M.Eu.Tarefa = null;
            M.CameraRelativa = 0;
        }

        protected Coisa Inimigo(PedHash modelo, Vector3 onde, string rotulo, float dps, int vida = 100)
        {
            Coisa c = M.CriarPessoa(modelo, onde, (M.Eu.Onde - onde).ToHeading(), rotulo, Lado.Inimigo);
            c.Vida = c.VidaMaxima = vida;
            c.DanoPorSegundo = dps;
            c.Arma = (uint)WeaponHash.Pistol;
            c.DaMissao = true;
            c.Tarefa = new Atacar { Alvo = M.Eu, Nome = "atacar" };
            return c;
        }
    }
}

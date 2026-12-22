using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace Simulador
{
    public enum TipoDeCoisa { Pessoa, Veiculo, Objeto }

    /// <summary>Lado de cada pessoa na briga: o jogador, quem anda com ele, quem ataca e quem só passa.</summary>
    public enum Lado { Jogador, Amigo, Inimigo, Neutro, Policia }

    /// <summary>
    /// Uma pessoa, um veículo ou um objeto do mundo falso. O objeto do Script Hook V
    /// .NET (Ped, Vehicle, Prop) que o mod recebe aponta pra cá pelo __Bag["__coisa"].
    /// </summary>
    public sealed class Coisa
    {
        public int Handle;
        public TipoDeCoisa Tipo;
        public Entity Objeto;
        public Model Modelo;

        /// <summary>Nome pro relato ("Lamar", "carro de fuga").</summary>
        public string Rotulo;

        public Vector3 Posicao;
        public float Rumo;
        public Vector3 Velocidade;
        public bool Existe = true;
        public bool Visivel = true;
        public int Vida = 200;
        public int VidaMaxima = 200;
        public int Pontaria = 50;
        public int Colete;
        public bool Morta => Vida <= 0;
        public bool DaMissao;

        // Pessoa
        public Lado Lado = Lado.Neutro;
        public Coisa Veiculo;
        public int Assento = -1;
        public Tarefa Tarefa;
        public uint Arma = (uint)WeaponHash.Unarmed;
        public int Municao;
        public bool Atirando;

        /// <summary>Quantos de dano ele tira do jogador por segundo, se é inimigo e está a tiro.</summary>
        public float DanoPorSegundo;

        // Veículo
        public float VidaDoMotor = 1000f;
        public float VidaDaLataria = 1000f;
        public float VidaDoTanque = 1000f;
        public bool MotorLigado = true;
        public readonly List<Coisa> Ocupantes = new List<Coisa>();

        public Coisa Motorista
        {
            get
            {
                foreach (Coisa c in Ocupantes)
                    if (c.Assento == -1) return c;
                return null;
            }
        }

        public float Velocidade2D => new Vector3(Velocidade.X, Velocidade.Y, 0).Length();

        /// <summary>Pra frente, pelo rumo do GTA (0 = norte, 90 = oeste).</summary>
        public Vector3 Frente
        {
            get
            {
                double r = Rumo * Math.PI / 180.0;
                return new Vector3((float)-Math.Sin(r), (float)Math.Cos(r), 0);
            }
        }

        public Vector3 Direita
        {
            get
            {
                double r = Rumo * Math.PI / 180.0;
                return new Vector3((float)Math.Cos(r), (float)Math.Sin(r), 0);
            }
        }

        /// <summary>Onde está agora: dentro de um veículo, é a posição dele.</summary>
        public Vector3 Onde => Veiculo != null ? Veiculo.Posicao : Posicao;

        public override string ToString() => Rotulo ?? Tipo + " " + Handle;
    }

    /// <summary>O que uma pessoa está fazendo por conta do jogo ou do mod.</summary>
    public abstract class Tarefa
    {
        public string Nome;
        public bool Acabou;
        public override string ToString() => Nome;
    }

    /// <summary>Andar ou correr até um ponto (a pé).</summary>
    public sealed class IrAPe : Tarefa
    {
        public Vector3 Alvo;
        public float Velocidade = 5f;
        public float Chegada = 1f;
        public Coisa MiraEm;
        public bool Atira;
    }

    /// <summary>Dirigir até um ponto, ou vagar se Alvo é nulo.</summary>
    public sealed class Dirigir : Tarefa
    {
        public Vector3? Alvo;
        public float Velocidade = 20f;
        public float Chegada = 6f;
    }

    /// <summary>Dirigir atrás de outra coisa (perseguir ou acompanhar).</summary>
    public sealed class Perseguir : Tarefa
    {
        public Coisa Alvo;
        public float Velocidade = 30f;
        public float Distancia = 10f;
    }

    /// <summary>Seguir pontos em ordem, dirigindo ou a pé: a rota dos personagens da missão.</summary>
    public sealed class Rota : Tarefa
    {
        public List<Vector3> Pontos = new List<Vector3>();
        public int Indice;
        public float Velocidade = 20f;

        /// <summary>Se dado, a pessoa espera quando fica mais longe que isso do jogador (o "elástico" das corridas).</summary>
        public float EsperaPeloJogador;
    }

    /// <summary>Andar até um veículo e entrar.</summary>
    public sealed class EntrarNoVeiculo : Tarefa
    {
        public Coisa Veiculo;
        public int Assento = -1;
    }

    /// <summary>Ficar parado atirando em alguém.</summary>
    public sealed class Atacar : Tarefa
    {
        public Coisa Alvo;
    }
}

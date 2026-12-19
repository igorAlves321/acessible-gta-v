using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// De onde o radar está olhando nesta varredura: o corpo (jogador ou
    /// carro), a posição e pra onde ele está virado.
    /// </summary>
    internal sealed class PosturaDoRadar
    {
        public Ped Jogador { get; }

        /// <summary>O carro em que o jogador está, ou null a pé.</summary>
        public Vehicle Carro { get; }

        public Vector3 Posicao { get; }
        public Vector3 Frente { get; }
        public Vector3 Direita { get; }
        public float Velocidade { get; }
        public bool DeRe { get; }

        // Metade do comprimento e da largura do carro: as distâncias contam a
        // partir da lataria, não do meio do carro. A pé, zero.
        public float MeioComprimento { get; }
        public float MeiaLargura { get; }

        public bool NoCarro => Carro != null;

        public PosturaDoRadar(Ped jogador)
        {
            Jogador = jogador;
            Carro = Veiculos.AtualDe(jogador);

            Entity corpo = (Entity)Carro ?? jogador;
            Posicao = corpo.Position;
            Frente = Geometria.DirecaoNoChao(corpo.ForwardVector);
            Direita = Geometria.ADireitaDe(Frente);

            Vector3 velocidade = corpo.Velocity;
            Velocidade = velocidade.Length();
            DeRe = Velocidade > (NoCarro ? 1f : 0.5f)
                && Vector3.Dot(Frente, Geometria.DirecaoNoChao(velocidade)) < -0.3f;

            if (!NoCarro)
                return;

            var (cantoTraseiro, cantoDianteiro) = Carro.Model.Dimensions;
            Vector3 tamanho = cantoDianteiro - cantoTraseiro;
            MeioComprimento = Math.Max(1f, tamanho.Y / 2f);
            MeiaLargura = Math.Max(0.6f, tamanho.X / 2f);
        }
    }
}

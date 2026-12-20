using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O texto da situação do voo de precisão: altura do chão, onde está o alvo
    /// (distância, direção, lado e altura) e, se ele anda, se você chega perto.
    /// </summary>
    internal static class SituacaoDePrecisao
    {
        /// <summary>Diferença de altura que ainda é "na mesma altura".</summary>
        private const float MesmaAltura = 2f;

        /// <summary>Abaixo disso o alvo é tratado como parado.</summary>
        private const float AlvoParadoMs = 3f;

        /// <summary>Abaixo disso é "mesma velocidade" do alvo.</summary>
        private const float MesmaVelocidadeMs = 1.5f;

        public static string Descrever(Ped eu, AlvoDePrecisao alvo, IEnumerable<string> extras)
        {
            var partes = new List<string>();
            partes.Add(AlturaDeVoo.Medir(eu, out float altura)
                ? Texto.De("{0} do chão", TextoDeDistancia.Metros(altura))
                : Texto.De("fora do ar"));

            partes.Add(alvo == null || !alvo.Existe ? Texto.De("sem alvo") : DoAlvo(eu, alvo));

            foreach (string extra in extras)
            {
                if (!string.IsNullOrEmpty(extra))
                    partes.Add(extra);
            }

            return string.Join(". ", partes) + ".";
        }

        /// <summary>"Objetivo azul, 120 metros a nordeste, à direita, 30 metros abaixo, aproximando a 12 quilômetros por hora".</summary>
        public static string DoAlvo(Ped eu, AlvoDePrecisao alvo)
        {
            Entity corpo = Corpo.De(eu);
            Vector3 aqui = corpo.Position;
            Vector3 la = alvo.Posicao;

            Geometria.LadoDoAlvo(corpo, la, out float frente, out float direita);
            string texto = alvo.Nome + ", "
                + TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(aqui, la)) + " "
                + Bussola.Direcao(la - aqui) + ", "
                + Bussola.LadoRelativo(frente, direita) + ", "
                + Altura(alvo.Topo - aqui.Z);

            string movimento = Movimento(corpo, alvo.Coisa);
            return movimento == null ? texto : texto + ", " + movimento;
        }

        private static string Altura(float diferenca)
        {
            if (Math.Abs(diferenca) < MesmaAltura)
                return Texto.De("na mesma altura");

            string quanto = TextoDeDistancia.Metros(Math.Abs(diferenca));
            return diferenca > 0f ? Texto.De("{0} acima", quanto) : Texto.De("{0} abaixo", quanto);
        }

        /// <summary>Se a distância até um alvo que anda diminui ou aumenta. Null se o alvo está parado.</summary>
        private static string Movimento(Entity eu, Entity alvo)
        {
            if (alvo == null || !alvo.Exists() || alvo.Velocity.Length() < AlvoParadoMs)
                return null;

            Vector3 ateOAlvo = alvo.Position - eu.Position;
            if (ateOAlvo.Length() < 0.1f)
                return null;

            float chegando = Vector3.Dot(eu.Velocity - alvo.Velocity, Vector3.Normalize(ateOAlvo));
            if (Math.Abs(chegando) < MesmaVelocidadeMs)
                return Texto.De("na mesma velocidade dele");

            string quanto = TextoDeVelocidade.Kmh(Math.Abs(chegando));
            return chegando > 0f ? Texto.De("aproximando a {0}", quanto) : Texto.De("afastando a {0}", quanto);
        }
    }
}

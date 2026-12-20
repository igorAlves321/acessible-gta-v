using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// As falas do guia de manobra: curtas, com o que muda a mão primeiro.
    /// "6 metros à frente, 1 metro à esquerda." Os metros são sempre de onde
    /// o alvo está, a partir de você.
    /// </summary>
    public static class FalaDaManobra
    {
        /// <summary>Menos que isso de lado é estar centrado no alvo.</summary>
        public const float CentradoM = 0.4f;

        // Menos que isso pra frente ou pra trás, só o lado importa.
        private const float NaAlturaM = 0.5f;

        // Acima disso de lado, vale dizer pra que lado virar.
        private const float LadoPraVirarM = 0.6f;

        /// <summary>Menos que isso de diferença de rumo com um veículo alvo é estar reto com ele.</summary>
        public const float RetoGraus = 8f;

        // Mais que isso já é estar de frente pra ele, não torto.
        private const float AoContrarioGraus = 135f;

        // Os graus falados vão de 5 em 5: o volante não acerta menos que isso.
        private const float PassoDosGraus = 5f;

        /// <summary>Menos que isso de diferença de velocidade com o alvo andando é a mesma velocidade.</summary>
        public const float MesmaVelocidadeMs = 0.8f; // uns 3 km/h

        /// <summary>
        /// "6 metros à frente, 1 metro à esquerda." ou "3 metros atrás, centrado." Com um
        /// veículo alvo, também o ângulo e, se ele anda, a diferença de velocidade:
        /// "2 metros à frente, centrado, torto 10 graus pra direita, 5 quilômetros por hora mais rápido."
        /// </summary>
        public static string Curta(MedidaDaManobra medida)
        {
            var partes = new List<string>();
            if (Math.Abs(medida.Frente) >= NaAlturaM)
                partes.Add(medida.Frente > 0f
                    ? Texto.De("{0} à frente", TextoDeDistancia.Metros(medida.Frente))
                    : Texto.De("{0} atrás", TextoDeDistancia.Metros(-medida.Frente)));
            partes.Add(Lado(medida.Lado));

            string angulo = Angulo(medida);
            if (angulo != null)
                partes.Add(angulo);
            if (medida.AlvoAndando)
                partes.Add(Velocidade(medida.VelocidadeRelativa));

            return string.Join(", ", partes) + ".";
        }

        /// <summary>"torto 10 graus pra direita", "virado ao contrário", ou null se está reto com ele.</summary>
        private static string Angulo(MedidaDaManobra medida)
        {
            float tamanho = Math.Abs(medida.Angulo);
            if (!medida.TemAngulo || tamanho < RetoGraus)
                return null;
            if (tamanho > AoContrarioGraus)
                return Texto.De("virado ao contrário");

            int graus = (int)(Math.Round(tamanho / PassoDosGraus) * PassoDosGraus);
            return medida.Angulo > 0f
                ? Texto.De("torto {0} graus pra direita", graus)
                : Texto.De("torto {0} graus pra esquerda", graus);
        }

        /// <summary>"5 quilômetros por hora mais rápido", "mais devagar" ou "mesma velocidade", em relação ao alvo.</summary>
        private static string Velocidade(float relativa)
        {
            if (Math.Abs(relativa) < MesmaVelocidadeMs)
                return Texto.De("mesma velocidade");
            string kmh = TextoDeVelocidade.Kmh(Math.Abs(relativa));
            return relativa > 0f ? Texto.De("{0} mais rápido", kmh) : Texto.De("{0} mais devagar", kmh);
        }

        /// <summary>"centrado", "1 metro à esquerda", "menos de 1 metro à direita".</summary>
        public static string Lado(float lado)
        {
            if (Math.Abs(lado) < CentradoM)
                return Texto.De("centrado");
            string metros = TextoDeDistancia.Metros(Math.Abs(lado));
            return lado > 0f ? Texto.De("{0} à direita", metros) : Texto.De("{0} à esquerda", metros);
        }

        /// <summary>A medida com a tecla do que fazer: "Dê ré com S, virando com A." Sem a tecla, só a medida.</summary>
        public static string ComDica(MedidaDaManobra medida, string nome)
        {
            if (medida.Chegou)
                return Chegada(medida, nome);

            string dica = medida.NoVeiculo ? DicaNoVeiculo(medida) : null;
            return dica == null ? Curta(medida) : Curta(medida) + " " + dica;
        }

        /// <summary>
        /// "No ponto. Pare." no veículo; "No ponto." a pé. Num veículo alvo, que pode estar
        /// andando, "Chegou: Flatbed.", sem mandar parar.
        /// </summary>
        public static string Chegada(MedidaDaManobra medida, string nome)
        {
            if (medida.AlvoEhVeiculo)
                return Texto.De("Chegou: {0}.", nome);
            return medida.NoVeiculo ? Texto.De("No ponto. Pare.") : Texto.De("No ponto.");
        }

        /// <summary>
        /// Dando ré, virar pra um lado leva a traseira pra esse mesmo lado: o alvo
        /// atrás à esquerda pede ré virando com a tecla da esquerda.
        /// </summary>
        private static string DicaNoVeiculo(MedidaDaManobra medida)
        {
            string virar = null;
            if (Math.Abs(medida.Lado) >= LadoPraVirarM)
                virar = Tecla(medida.Lado > 0f ? Control.VehicleMoveRightOnly : Control.VehicleMoveLeftOnly);

            if (medida.Atras)
            {
                string re = Tecla(Control.VehicleBrake);
                if (re == null)
                    return null;
                return virar == null ? Texto.De("Dê ré com {0}.", re) : Texto.De("Dê ré com {0}, virando com {1}.", re, virar);
            }

            return virar == null ? null : Texto.De("Vire com {0}.", virar);
        }

        /// <summary>O nome da tecla no teclado, ou null no controle ou quando o jogo não diz.</summary>
        private static string Tecla(Control controle)
        {
            if (!ControlesDoJogador.NoTecladoEMouse())
                return null;
            return TeclaDoJogo.TentarDoJogador(controle, out string tecla) ? tecla : null;
        }
    }
}

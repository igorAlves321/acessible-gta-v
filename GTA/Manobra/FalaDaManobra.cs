using System;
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

        /// <summary>"6 metros à frente, 1 metro à esquerda." ou "3 metros atrás, centrado."</summary>
        public static string Curta(MedidaDaManobra medida)
        {
            string lado = Lado(medida.Lado);
            if (Math.Abs(medida.Frente) < NaAlturaM)
                return lado + ".";

            string frente = medida.Frente > 0f
                ? Texto.De("{0} à frente", TextoDeDistancia.Metros(medida.Frente))
                : Texto.De("{0} atrás", TextoDeDistancia.Metros(-medida.Frente));
            return frente + ", " + lado + ".";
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
        public static string ComDica(MedidaDaManobra medida)
        {
            if (medida.Chegou)
                return Chegada(medida);

            string dica = medida.NoVeiculo ? DicaNoVeiculo(medida) : null;
            return dica == null ? Curta(medida) : Curta(medida) + " " + dica;
        }

        /// <summary>"No ponto. Pare." no veículo; "No ponto." a pé.</summary>
        public static string Chegada(MedidaDaManobra medida) =>
            medida.NoVeiculo ? Texto.De("No ponto. Pare.") : Texto.De("No ponto.");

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

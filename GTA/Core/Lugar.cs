using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Onde uma coisa está em relação a uma pessoa, em palavras.</summary>
    public static class Lugar
    {
        /// <summary>"12 metros, à direita". Num veículo, o lado é em relação à frente dele.</summary>
        public static string EmVoltaDe(Ped pessoa, Vector3 ponto)
        {
            Entity corpo = Corpo.De(pessoa);
            Geometria.LadoDoAlvo(corpo, ponto, out float frente, out float direita);
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(corpo.Position, ponto))
                + ", " + Bussola.LadoRelativo(frente, direita);
        }
    }
}

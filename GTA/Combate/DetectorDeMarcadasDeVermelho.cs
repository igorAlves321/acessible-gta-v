using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Pessoas que a missão marcou de vermelho sem serem inimigas, como os reféns do
    /// Prólogo: a missão pede pra mirar nelas, então a mira presa também pode segurá-las.
    /// </summary>
    public static class DetectorDeMarcadasDeVermelho
    {
        /// <summary>As marcadas vivas que não estão entre os inimigos, da mais perto pra mais longe.</summary>
        public static List<Ped> Filtrar(IEnumerable<Ped> pessoas, ICollection<Ped> inimigos, Ped jogador)
        {
            var marcadas = new List<Ped>();
            foreach (Ped pessoa in pessoas)
            {
                if (pessoa.Exists() && !pessoa.IsDead && !inimigos.Contains(pessoa) && MarcadaDeVermelho(pessoa))
                    marcadas.Add(pessoa);
            }

            Vector3 origem = jogador.Position;
            marcadas.Sort((a, b) =>
                origem.DistanceToSquared(a.Position).CompareTo(origem.DistanceToSquared(b.Position)));
            return marcadas;
        }

        /// <summary>Vermelho é a cor que o jogo dá ao que é inimigo ou alvo da missão. A pessoa pode ter mais de um marcador.</summary>
        public static bool MarcadaDeVermelho(Ped pessoa)
        {
            foreach (Blip marcador in pessoa.AttachedBlips)
            {
                if (marcador != null && marcador.Exists() && EhVermelho(marcador.Color)
                    && !ExibicaoDoMarcador.Escondido(marcador) && !MarcadorDeAmigo.Eh(marcador))
                    return true;
            }

            return false;
        }

        /// <summary>O jogo tem vários números pro mesmo vermelho, e a missão usa qualquer um deles.</summary>
        public static bool EhVermelho(BlipColor cor) =>
            cor == BlipColor.Red || cor == BlipColor.Red2 || cor == BlipColor.Red3 || cor == BlipColor.Red4;
    }
}

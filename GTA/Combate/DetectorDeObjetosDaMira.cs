using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Objetos e pontos que a mira presa pode pegar: o que a missão marcou no mapa
    /// (o alarme do banco, uma corrente), as vitrines da joalheria e os pontos
    /// marcados de vermelho no chão, sem nada em cima.
    /// </summary>
    public static class DetectorDeObjetosDaMira
    {
        // Ponto marcado de vermelho só é alvo perto: longe, é pra onde ir, não onde atirar.
        private const float RaioDosPontos = 50f; // metros

        // As vitrines só importam dentro da loja.
        private const float RaioDasVitrines = 30f; // metros

        // Modelos das vitrines inteiras da joalheria. Os nomes vêm de listas públicas de
        // modelos do jogo e ainda não foram conferidos no jogo: se não baterem, nenhuma vitrine aparece.
        private static readonly Model[] Vitrines =
        {
            new Model("des_jewel_cab_start"),
            new Model("des_jewel_cab2_start"),
            new Model("des_jewel_cab3_start"),
            new Model("des_jewel_cab4_start"),
        };

        /// <summary>Do mais perto pro mais longe.</summary>
        public static List<CoisaNaMira> Procurar(Ped jogador, float raio)
        {
            Vector3 aqui = jogador.Position;
            var achados = new List<CoisaNaMira>();
            var objetosVistos = new HashSet<int>();

            foreach (Blip marcador in World.GetAllBlips())
            {
                if (marcador == null || !marcador.Exists() || marcador.Alpha == 0 || ExibicaoDoMarcador.Escondido(marcador))
                    continue;

                Entity dono = marcador.Entity;
                if (dono is Prop objeto && objeto.Exists() && aqui.DistanceTo(objeto.Position) <= raio)
                {
                    objetosVistos.Add(objeto.Handle);
                    achados.Add(CoisaNaMira.DeObjeto(objeto, Texto.De("Objeto marcado")));
                }
                else if (dono == null && EhPontoVermelho(marcador) && aqui.DistanceTo(marcador.Position) <= RaioDosPontos)
                {
                    achados.Add(CoisaNaMira.DePonto(marcador));
                }
            }

            foreach (Prop vitrine in World.GetNearbyProps(aqui, RaioDasVitrines, Vitrines))
            {
                if (vitrine.Exists() && objetosVistos.Add(vitrine.Handle))
                    achados.Add(CoisaNaMira.DeObjeto(vitrine, Texto.De("Vitrine")));
            }

            achados.Sort((a, b) => aqui.DistanceToSquared(a.Centro).CompareTo(aqui.DistanceToSquared(b.Centro)));
            return achados;
        }

        // O círculo comum é o que a missão usa pra um lugar; os de ícone são lojas, casas e afins.
        private static bool EhPontoVermelho(Blip marcador) =>
            marcador.Color == BlipColor.Red
            && (marcador.Sprite == BlipSprite.Standard || marcador.Sprite == BlipSprite.BigBlip);
    }
}

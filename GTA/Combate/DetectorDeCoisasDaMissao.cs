using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Os veículos e objetos que a missão marcou de vermelho, que é a cor do que ela
    /// manda atacar. A mira presa vai neles sozinha quando não há pessoa pra mirar.
    /// Ponto vermelho sem nada em cima fica de fora: pode ser só um lugar pra ir.
    /// </summary>
    public static class DetectorDeCoisasDaMissao
    {
        /// <summary>Do mais perto pro mais longe.</summary>
        public static List<CoisaNaMira> Procurar(Ped jogador, float raioDosVeiculos, float raioDosObjetos)
        {
            Vector3 aqui = jogador.Position;
            Vehicle meu = Veiculos.AtualDe(jogador);
            var achadas = new List<CoisaNaMira>();

            foreach (Blip marcador in World.GetAllBlips())
            {
                if (marcador == null || !marcador.Exists() || marcador.Color != BlipColor.Red || ExibicaoDoMarcador.Escondido(marcador))
                    continue;

                Entity dono = marcador.Entity;
                if (dono is Vehicle veiculo && veiculo.Exists() && !veiculo.IsDead && veiculo != meu
                    && aqui.DistanceTo(veiculo.Position) <= raioDosVeiculos)
                    achadas.Add(CoisaNaMira.DeVeiculo(veiculo));
                else if (dono is Prop objeto && objeto.Exists() && aqui.DistanceTo(objeto.Position) <= raioDosObjetos)
                    achadas.Add(CoisaNaMira.DeObjeto(objeto, Texto.De("Objeto marcado")));
            }

            achadas.Sort((a, b) => aqui.DistanceToSquared(a.Centro).CompareTo(aqui.DistanceToSquared(b.Centro)));
            return achadas;
        }
    }
}

using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Veículos que a mira presa pode pegar: com um inimigo dentro, ou com o
    /// marcador vermelho que a missão põe no que é pra destruir.
    /// </summary>
    public static class DetectorDeVeiculosInimigos
    {
        /// <summary>Os veículos inimigos inteiros, do mais perto pro mais longe.</summary>
        /// <param name="ehDaEquipe">Segurança do mod nunca é inimigo, nem o veículo em que ele está.</param>
        public static List<Vehicle> Procurar(Ped jogador, float raio, Func<Ped, bool> ehDaEquipe)
        {
            Vehicle meu = Veiculos.AtualDe(jogador);
            bool procurado = Game.Player.WantedLevel > 0;
            var achados = new List<Vehicle>();

            foreach (Vehicle veiculo in World.GetNearbyVehicles(jogador, raio))
            {
                if (!veiculo.Exists() || veiculo.IsDead || (meu != null && veiculo.Handle == meu.Handle))
                    continue;
                if (Array.Exists(veiculo.Occupants, ehDaEquipe.Invoke))
                    continue;
                if (TemInimigoDentro(veiculo, jogador, procurado) || MarcadoPraDestruir(veiculo))
                    achados.Add(veiculo);
            }

            Vector3 origem = jogador.Position;
            achados.Sort((a, b) =>
                origem.DistanceToSquared(a.Position).CompareTo(origem.DistanceToSquared(b.Position)));
            return achados;
        }

        private static bool TemInimigoDentro(Vehicle veiculo, Ped jogador, bool procurado)
        {
            foreach (Ped pessoa in veiculo.Occupants)
            {
                if (pessoa != null && pessoa.Handle != jogador.Handle && DetectorDeInimigos.EhInimigo(pessoa, jogador, procurado))
                    return true;
            }

            return false;
        }

        /// <summary>Vermelho é a cor que o jogo dá ao que é inimigo ou alvo da missão.</summary>
        private static bool MarcadoPraDestruir(Vehicle veiculo)
        {
            Blip marcador = veiculo.AttachedBlip;
            return marcador != null && marcador.Exists() && marcador.Color == BlipColor.Red
                && !ExibicaoDoMarcador.Escondido(marcador);
        }
    }
}

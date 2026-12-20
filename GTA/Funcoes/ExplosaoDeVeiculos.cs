using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Explode os veículos em volta do jogador. Ficam de fora o veículo dele (com o
    /// reboque e o que ele guincha), os da
    /// equipe de seguranças, os de missão (que incluem os criados por script), os
    /// trens e os que levam o jogador, um companheiro ou alguém da história.
    /// </summary>
    public static class ExplosaoDeVeiculos
    {
        /// <summary>Até onde procura, em metros.</summary>
        public const float Raio = 30f;

        // Palpite, a conferir no jogo: um carro explodindo machuca a uns 8 metros.
        // Mais perto que isso, o jogador cego não teria como se afastar antes.
        private const float DistanciaSegura = 10f;

        public struct Resultado
        {
            public int Explodidos;

            /// <summary>Podiam explodir, mas estavam perto demais do jogador.</summary>
            public int PertoDemais;
        }

        /// <param name="daEquipe">Diz se o veículo é dos seguranças ou do mordomo.</param>
        public static Resultado Explodir(Ped jogador, Func<Vehicle, bool> daEquipe)
        {
            var resultado = new Resultado();
            int grupoDoJogador = Pessoas.GrupoDoJogador();
            HashSet<int> doJogador = VeiculosDoJogador(jogador);
            foreach (Vehicle veiculo in World.GetNearbyVehicles(jogador.Position, Raio))
            {
                if (doJogador.Contains(veiculo.Handle) || !PodeExplodir(veiculo, jogador, grupoDoJogador, daEquipe))
                    continue;

                if (veiculo.Position.DistanceTo(jogador.Position) < DistanciaSegura)
                {
                    resultado.PertoDemais++;
                    continue;
                }

                veiculo.Explode();
                resultado.Explodidos++;
            }

            return resultado;
        }

        private static bool PodeExplodir(Vehicle veiculo, Ped jogador, int grupoDoJogador, Func<Vehicle, bool> daEquipe)
        {
            if (!veiculo.Exists() || veiculo.IsDead || veiculo.Type == VehicleType.Train)
                return false;
            if (EhDeMissao(veiculo) || daEquipe(veiculo))
                return false;

            return Array.TrueForAll(veiculo.Occupants, pessoa => PessoaQualquer(pessoa, jogador, grupoDoJogador));
        }

        /// <summary>O veículo atual e o último do jogador, com o reboque e o guinchado de cada um.</summary>
        private static HashSet<int> VeiculosDoJogador(Ped jogador)
        {
            var doJogador = new HashSet<int>();
            foreach (Vehicle veiculo in new[] { Veiculos.AtualDe(jogador), Game.Player.LastVehicle })
            {
                if (veiculo == null || !veiculo.Exists())
                    continue;

                doJogador.Add(veiculo.Handle);
                int reboque = Veiculos.ReboqueDe(veiculo);
                if (reboque != 0)
                    doJogador.Add(reboque);

                Vehicle guinchado = veiculo.TowedVehicle;
                if (guinchado != null && guinchado.Exists())
                    doJogador.Add(guinchado.Handle);
            }

            return doJogador;
        }

        /// <summary>Gente da rua: nem o jogador, nem companheiro, nem personagem que um script segura.</summary>
        private static bool PessoaQualquer(Ped pessoa, Ped jogador, int grupoDoJogador)
        {
            return pessoa != jogador
                && !EhDeMissao(pessoa)
                && !Pessoas.EhCompanheiro(pessoa, jogador, grupoDoJogador);
        }

        private static bool EhDeMissao(Entity entidade) =>
            Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, entidade);
    }
}

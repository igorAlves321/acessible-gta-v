using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Explode os veículos em volta do jogador. Ficam de fora o veículo dele (com o
    /// reboque e o que ele guincha), os da equipe de seguranças, os de missão (que
    /// incluem os criados por script), os trens e os que levam alguém protegido: o
    /// jogador, um segurança, um companheiro ou alguém da história.
    /// Nenhuma explosão acontece perto de algo protegido, nem perto de um veículo
    /// que ficou de fora, que poderia explodir em cadeia.
    /// </summary>
    public static class ExplosaoDeVeiculos
    {
        /// <summary>Até onde procura, em metros.</summary>
        public const float Raio = 30f;

        // Palpite, a conferir no jogo: um carro explodindo machuca a uns 8 metros.
        // Mais perto que isso, quem está ali não teria como se afastar antes.
        private const float DistanciaSegura = 10f;

        public struct Resultado
        {
            public int Explodidos;

            /// <summary>Podiam explodir, mas estavam perto demais de algo protegido.</summary>
            public int PertoDemais;
        }

        /// <param name="veiculoDaEquipe">Diz se o veículo é dos seguranças ou do mordomo.</param>
        /// <param name="ehSeguranca">Diz se a pessoa é segurança ou o mordomo.</param>
        public static Resultado Explodir(Ped jogador, Func<Vehicle, bool> veiculoDaEquipe, Func<Ped, bool> ehSeguranca)
        {
            int grupoDoJogador = Pessoas.GrupoDoJogador();
            bool Protegida(Ped pessoa) => pessoa == jogador || ehSeguranca(pessoa) || EhDeMissao(pessoa)
                || Pessoas.EhCompanheiro(pessoa, jogador, grupoDoJogador);

            // Procura além do raio: o que está protegido logo depois dele também não pode ser pego.
            float alcance = Raio + DistanciaSegura;
            HashSet<int> doJogador = VeiculosDoJogador(jogador);
            var alvos = new List<Vehicle>();
            var protegidos = new List<Vector3> { jogador.Position };

            foreach (Vehicle veiculo in World.GetNearbyVehicles(jogador.Position, alcance))
            {
                if (!veiculo.Exists() || veiculo.IsDead || veiculo.Type == VehicleType.Train)
                    continue;

                if (doJogador.Contains(veiculo.Handle) || VeiculoProtegido(veiculo, veiculoDaEquipe, Protegida))
                    protegidos.Add(veiculo.Position);
                else if (veiculo.Position.DistanceTo(jogador.Position) <= Raio)
                    alvos.Add(veiculo);
            }

            foreach (Ped pessoa in World.GetNearbyPeds(jogador.Position, alcance))
            {
                if (pessoa.Exists() && !pessoa.IsDead && Protegida(pessoa))
                    protegidos.Add(pessoa.Position);
            }

            int pertoDemais = TirarOsPertoDemais(alvos, protegidos);
            foreach (Vehicle veiculo in alvos)
                veiculo.Explode();

            return new Resultado { Explodidos = alvos.Count, PertoDemais = pertoDemais };
        }

        private static bool VeiculoProtegido(Vehicle veiculo, Func<Vehicle, bool> veiculoDaEquipe, Func<Ped, bool> protegida)
        {
            return EhDeMissao(veiculo) || veiculoDaEquipe(veiculo) || Array.Exists(veiculo.Occupants, pessoa => protegida(pessoa));
        }

        /// <summary>
        /// Tira dos alvos os que estão perto de algo protegido. Quem sai também
        /// passa a ser protegido, porque explodir do lado dele o explodiria em cadeia.
        /// Repete até nenhum sair.
        /// </summary>
        /// <returns>Quantos saíram.</returns>
        private static int TirarOsPertoDemais(List<Vehicle> alvos, List<Vector3> protegidos)
        {
            int tirados = 0;
            bool tirouAlgum = true;
            while (tirouAlgum)
            {
                tirouAlgum = false;
                for (int i = alvos.Count - 1; i >= 0; i--)
                {
                    Vector3 lugar = alvos[i].Position;
                    if (!protegidos.Exists(protegido => protegido.DistanceTo(lugar) < DistanciaSegura))
                        continue;

                    protegidos.Add(lugar);
                    alvos.RemoveAt(i);
                    tirados++;
                    tirouAlgum = true;
                }
            }

            return tirados;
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

        private static bool EhDeMissao(Entity entidade) =>
            Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, entidade);
    }
}

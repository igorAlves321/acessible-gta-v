using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace Simulador
{
    /// <summary>O que o mundo falso sabe de cada modelo: tipo, nome no jogo e tamanho.</summary>
    public static class Modelos
    {
        public enum Tipo { Desconhecido, Humano, Animal, Carro, Moto, Bicicleta, Barco, Helicoptero, Aviao, Objeto }

        private static readonly Dictionary<int, (Tipo tipo, string nome, bool mulher)> Tabela = new Dictionary<int, (Tipo, string, bool)>();

        static Modelos()
        {
            foreach (PedHash p in new[] { PedHash.Michael, PedHash.Franklin, PedHash.Trevor, PedHash.LamarDavis, PedHash.Brad,
                         PedHash.Cop01SMY, PedHash.Security01SMM, PedHash.Business01AMY, PedHash.Bankman, PedHash.MexGoon01GMY,
                         PedHash.MexGoon02GMY, PedHash.MexGoon03GMY, PedHash.SiemonYetarian })
                Tabela[(int)p] = (Tipo.Humano, null, false);
            Tabela[(int)PedHash.Business01AFY] = (Tipo.Humano, null, true);
            Tabela[(int)PedHash.Chop] = (Tipo.Animal, null, false);

            Carro(VehicleHash.RapidGT, "Rapid GT");
            Carro(VehicleHash.Ninef, "9F");
            Carro(VehicleHash.Police3, "Viatura");
            Carro(VehicleHash.Sheriff, "Viatura do xerife");
            Carro(VehicleHash.RancherXL2, "Rancher XL");
            Carro(VehicleHash.BJXL, "BeeJay XL");
            Carro(VehicleHash.Emperor, "Emperor");
            Carro(VehicleHash.Asea2, "Asea");
            Carro(VehicleHash.Buffalo, "Buffalo");
            Tabela[unchecked((int)VehicleHash.Sanchez)] = (Tipo.Moto, "Sanchez", false);
            Tabela[unchecked((int)VehicleHash.Bagger)] = (Tipo.Moto, "Bagger", false);
        }

        private static void Carro(VehicleHash h, string nome) => Tabela[unchecked((int)h)] = (Tipo.Carro, nome, false);

        public static Tipo TipoDe(Model m) => Tabela.TryGetValue(m.Hash, out var t) ? t.tipo : Tipo.Desconhecido;

        public static string NomeDe(Model m) => Tabela.TryGetValue(m.Hash, out var t) ? t.nome : null;

        public static bool Mulher(Model m) => Tabela.TryGetValue(m.Hash, out var t) && t.mulher;

        public static bool EhVeiculo(Model m) => TipoDe(m) is Tipo.Carro or Tipo.Moto or Tipo.Bicicleta or Tipo.Barco or Tipo.Helicoptero or Tipo.Aviao;

        public static bool EhPessoa(Model m) => TipoDe(m) is Tipo.Humano or Tipo.Animal;

        /// <summary>O canto de trás embaixo e o da frente em cima, em metros, como Model.Dimensions.</summary>
        public static (Vector3, Vector3) Tamanho(Model m) => TipoDe(m) switch
        {
            Tipo.Carro => (new Vector3(-1f, -2.3f, -0.6f), new Vector3(1f, 2.3f, 1f)),
            Tipo.Moto => (new Vector3(-0.4f, -1.1f, -0.5f), new Vector3(0.4f, 1.1f, 0.8f)),
            Tipo.Humano or Tipo.Animal => (new Vector3(-0.3f, -0.3f, -1f), new Vector3(0.3f, 0.3f, 0.9f)),
            _ => (new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, 0.5f)),
        };
    }
}

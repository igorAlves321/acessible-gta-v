using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Acompanha lataria, motor e tanque do veículo do jogador e diz o que caiu
    /// de faixa desde a última leitura. Trocar de veículo recomeça sem aviso.
    /// </summary>
    internal sealed class VigiaDeDanoDoVeiculo
    {
        // Frações da saúde de cada parte em que o aviso é dito.
        private static readonly float[] LimitesDoVeiculo = { 0.75f, 0.5f, 0.25f, 0.1f };

        private sealed class Parte
        {
            public readonly string Nome;
            public readonly Func<Vehicle, float> Saude;
            public readonly FaixasDeDano Faixas = new FaixasDeDano(LimitesDoVeiculo);

            public Parte(string nome, Func<Vehicle, float> saude)
            {
                Nome = nome;
                Saude = saude;
            }

            public float Fracao(Vehicle veiculo) => Saude(veiculo) / Veiculos.SaudeCheia;
        }

        private readonly Parte[] _partes =
        {
            new Parte("Lataria", veiculo => veiculo.BodyHealth),
            new Parte("Motor", veiculo => veiculo.EngineHealth),
            new Parte("Tanque", veiculo => veiculo.PetrolTankHealth),
        };

        private int _veiculo;

        /// <summary>"Motor, 48%. Tanque, 23%." com o que piorou, ou null.</summary>
        public string Conferir(Vehicle veiculo)
        {
            if (veiculo.Handle != _veiculo)
            {
                _veiculo = veiculo.Handle;
                foreach (Parte parte in _partes)
                    parte.Faixas.Comecar(parte.Fracao(veiculo));
                return null;
            }

            var pioraram = new List<string>();
            foreach (Parte parte in _partes)
            {
                if (parte.Faixas.Piorou(parte.Fracao(veiculo)))
                    pioraram.Add(Texto.De(parte.Nome) + ", " + Numeros.Porcentagem(parte.Saude(veiculo), Veiculos.SaudeCheia) + ".");
            }

            return pioraram.Count == 0 ? null : string.Join(" ", pioraram);
        }

        /// <summary>A pé: o próximo veículo, mesmo que seja o mesmo, recomeça sem aviso.</summary>
        public void Esquecer() => _veiculo = 0;
    }
}

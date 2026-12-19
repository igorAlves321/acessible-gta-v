using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Guarda os veículos que o mod criou, pra não acumular, e percebe quando o jogo some com um.</summary>
    public sealed class VeiculosCriados
    {
        private const int Maximo = 5;

        // O jogo pode apagar um veículo logo depois de criado. Mais tarde que isso não é surpresa.
        private const int TempoDeVigiaMs = 15000;

        private struct Criado
        {
            public Vehicle Veiculo;
            public string Nome;
            public int CriadoEm;
        }

        private readonly List<Criado> _criados = new List<Criado>();

        public void Guardar(Vehicle veiculo, string nome)
        {
            _criados.Add(new Criado { Veiculo = veiculo, Nome = nome, CriadoEm = Game.GameTime });
        }

        /// <summary>Se a lista está cheia, apaga o mais antigo sem ninguém dentro. Devolve o nome dele, ou null.</summary>
        public string AbrirEspaco()
        {
            _criados.RemoveAll(c => !c.Veiculo.Exists());
            if (_criados.Count < Maximo)
                return null;

            int qual = _criados.FindIndex(c => !TemGente(c.Veiculo));
            if (qual < 0)
            {
                // Todos ocupados: o jogo passa a cuidar do mais antigo e some com ele quando puder.
                _criados[0].Veiculo.MarkAsNoLongerNeeded();
                _criados.RemoveAt(0);
                return null;
            }

            Criado antigo = _criados[qual];
            _criados.RemoveAt(qual);
            antigo.Veiculo.Delete();
            return antigo.Nome;
        }

        /// <summary>Nomes dos que sumiram pouco depois de criados.</summary>
        public List<string> Sumidos()
        {
            List<string> nomes = _criados
                .FindAll(c => !c.Veiculo.Exists() && Game.GameTime - c.CriadoEm < TempoDeVigiaMs)
                .ConvertAll(c => c.Nome);
            _criados.RemoveAll(c => !c.Veiculo.Exists());
            return nomes;
        }

        /// <summary>Deixa os veículos por conta do jogo.</summary>
        public void Liberar()
        {
            foreach (Criado criado in _criados)
            {
                if (criado.Veiculo.Exists())
                    criado.Veiculo.MarkAsNoLongerNeeded();
            }

            _criados.Clear();
        }

        private static bool TemGente(Vehicle veiculo)
        {
            Ped motorista = veiculo.Driver;
            return veiculo.PassengerCount > 0 || (motorista != null && motorista.Exists());
        }
    }
}

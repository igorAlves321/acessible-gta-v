using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Um modelo que o jogo instalado tem, com o nome pronto pra falar.</summary>
    public sealed class ModeloDeVeiculo
    {
        public ModeloDeVeiculo(Model modelo, string nome)
        {
            Modelo = modelo;
            Nome = nome;
        }

        public Model Modelo { get; }

        public string Nome { get; }
    }

    /// <summary>
    /// Monta, em ordem alfabética, os modelos de uma classe que existem no jogo
    /// instalado. Lê poucos por tick, porque uma classe pode ter mais de cem.
    /// </summary>
    public sealed class ListaDeModelos
    {
        private const int ModelosPorTick = 20;

        private readonly Queue<VehicleHash> _faltam = new Queue<VehicleHash>();
        private readonly List<ModeloDeVeiculo> _lidos = new List<ModeloDeVeiculo>();

        public bool Montando { get; private set; }

        public void Comecar(VehicleClass classe)
        {
            _faltam.Clear();
            _lidos.Clear();
            foreach (VehicleHash modelo in Vehicle.GetAllModelsOfClass(classe))
                _faltam.Enqueue(modelo);
            Montando = true;
        }

        public void Cancelar() => Montando = false;

        /// <summary>Lê mais uma fatia. Devolve a lista pronta, ou null se ainda falta.</summary>
        public List<ModeloDeVeiculo> Continuar()
        {
            for (int i = 0; i < ModelosPorTick && _faltam.Count > 0; i++)
                Ler(_faltam.Dequeue());

            if (_faltam.Count > 0)
                return null;

            Montando = false;
            return EmOrdem();
        }

        private void Ler(VehicleHash qual)
        {
            var modelo = new Model(qual);

            // Trem criado como veículo comum derruba o jogo.
            if (modelo.IsInCdImage && modelo.IsVehicle && !modelo.IsTrain)
                _lidos.Add(new ModeloDeVeiculo(modelo, Veiculos.NomeDoModelo(modelo) ?? Texto.De("Sem nome, {0}", qual)));
        }

        private List<ModeloDeVeiculo> EmOrdem()
        {
            StringComparer ordem = StringComparer.Create(Idioma.Cultura, true);
            _lidos.Sort((a, b) => ordem.Compare(a.Nome, b.Nome));

            // O jogo dá o mesmo nome a versões diferentes do mesmo veículo.
            var prontos = new List<ModeloDeVeiculo>();
            int versao = 1;
            for (int i = 0; i < _lidos.Count; i++)
            {
                bool repetido = i > 0 && ordem.Compare(_lidos[i - 1].Nome, _lidos[i].Nome) == 0;
                versao = repetido ? versao + 1 : 1;
                prontos.Add(repetido
                    ? new ModeloDeVeiculo(_lidos[i].Modelo, Texto.De("{0}, versão {1}", _lidos[i].Nome, versao))
                    : _lidos[i]);
            }

            return prontos;
        }
    }
}

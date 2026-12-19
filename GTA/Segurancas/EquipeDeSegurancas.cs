using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>Quem são os seguranças de agora. Só ela apaga o que foi criado.</summary>
    public sealed class EquipeDeSegurancas
    {
        private const float DistanciaPraApagarCorpo = 60f;

        private readonly List<Seguranca> _todos = new List<Seguranca>();
        private readonly List<Ped> _corpos = new List<Ped>();
        private readonly RelacoesDaEquipe _relacoes = new RelacoesDaEquipe();

        public IReadOnlyList<Seguranca> Todos => _todos;

        public int Quantos => _todos.Count;

        public bool TemCorpos => _corpos.Count > 0;

        public Seguranca Mordomo => _todos.Find(s => s.EhMordomo);

        /// <summary>"Mordomo", "Segurança 2", ou null se a pessoa não é segurança.</summary>
        public string NomeDe(Ped pessoa) => _todos.Find(s => s.Pessoa == pessoa)?.Nome;

        public bool Contem(Ped pessoa) => _todos.Exists(s => s.Pessoa == pessoa);

        public bool TemNumero(int numero) => _todos.Exists(s => s.Numero == numero);

        /// <summary>O menor número sem dono. Assim, sem mordomo, o próximo chamado é ele.</summary>
        public int PrimeiroNumeroLivre()
        {
            int numero = Seguranca.NumeroDoMordomo;
            while (TemNumero(numero))
                numero++;
            return numero;
        }

        /// <summary>Passa a cuidar da pessoa. Chame logo depois de criar, antes de qualquer coisa que possa falhar.</summary>
        public Seguranca Entrar(Ped pessoa, int numero)
        {
            var novo = new Seguranca(pessoa, numero);
            _todos.Add(novo);
            _todos.Sort((a, b) => a.Numero.CompareTo(b.Numero));
            _relacoes.Incluir(pessoa);
            return novo;
        }

        /// <summary>Tira da equipe quem morreu ou sumiu, e devolve.</summary>
        public List<Seguranca> RetirarPerdidos()
        {
            List<Seguranca> perdidos = _todos.FindAll(s => !s.Vivo);
            foreach (Seguranca perdido in perdidos)
            {
                _todos.Remove(perdido);
                if (perdido.Pessoa.Exists())
                    _corpos.Add(perdido.Pessoa);
            }

            return perdidos;
        }

        /// <summary>Os corpos somem quando o jogador já se afastou.</summary>
        public void ApagarCorposDistantes(Ped jogador)
        {
            foreach (Ped corpo in _corpos.FindAll(c => !c.Exists()
                || Geometria.Distancia2D(c.Position, jogador.Position) > DistanciaPraApagarCorpo))
            {
                _corpos.Remove(corpo);
                Apagar(corpo);
            }

            if (_todos.Count == 0 && _corpos.Count == 0)
                _relacoes.Apagar();
        }

        public void Dispensar(Seguranca quem)
        {
            _todos.Remove(quem);
            Apagar(quem.Pessoa);
        }

        /// <summary>Apaga todo mundo, os corpos e as relações. Uma falha não impede o resto.</summary>
        public void DispensarTodos()
        {
            var pessoas = new List<Ped>(_corpos);
            pessoas.AddRange(_todos.ConvertAll(s => s.Pessoa));
            _todos.Clear();
            _corpos.Clear();

            foreach (Ped pessoa in pessoas)
                Limpeza.Tentar("um segurança", () => Apagar(pessoa));
            Limpeza.Tentar("as relações dos seguranças", _relacoes.Apagar);
        }

        private static void Apagar(Ped pessoa)
        {
            if (!pessoa.Exists())
                return;

            pessoa.LeaveGroup();
            pessoa.Delete();
        }
    }
}

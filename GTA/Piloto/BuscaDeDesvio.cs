using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Procura um ponto por onde dar a volta num obstáculo que a malha de caminhos do jogo
    /// não conhece, como a porta torta do cofre depois da explosão: livre em linha reta daqui
    /// até ele, e dele até o destino. Leva alguns frames: comece uma vez e atualize em todos.
    /// </summary>
    internal sealed class BuscaDeDesvio
    {
        private const float PassoDosAneisM = 1.5f;
        private const float RaioMaximoM = 7.5f;
        private const int PontosPorAnel = 12;

        /// <summary>O jogo tem um limite de testes de espaço ao mesmo tempo.</summary>
        private const int PontosPorVez = 6;

        /// <summary>Destino mais longe que isso: basta estar livre o começo do caminho até ele.</summary>
        private const float AlcanceAteODestinoM = 10f;

        /// <summary>Encostado no obstáculo, o teste que começa no próprio corpo já bateria nele.</summary>
        private const float FolgaDoCorpoM = 0.4f;

        /// <summary>O destino pode ser um objeto: o teste para antes de bater nele.</summary>
        private const float FolgaDoDestinoM = 1f;

        private const float DegrauMaximoM = 1f;
        private const float AndarDiferenteM = 2f;

        /// <summary>Um ponto tão perto de outro que não resolveu também não resolve.</summary>
        private const float MesmoPontoM = 1f;

        private const IntersectFlags Obstaculos = Sonda.CamadasDeParede | IntersectFlags.Vehicles;

        private readonly List<Vector3> _usados = new List<Vector3>();
        private readonly List<Candidato> _testando = new List<Candidato>();
        private readonly List<Candidato> _livres = new List<Candidato>();
        private Queue<Vector3> _faltam = new Queue<Vector3>();
        private Ped _pessoa;
        private Vector3 _daqui;
        private Vector3 _fim;

        public bool Procurando { get; private set; }

        public void Comecar(Ped pessoa, Vector3 destino)
        {
            Cancelar();
            _pessoa = pessoa;
            _daqui = pessoa.Position;

            Vector3 ateLa = Geometria.SemAltura(destino - _daqui);
            float alcance = Math.Min(ateLa.Length() - FolgaDoDestinoM, AlcanceAteODestinoM);
            _fim = _daqui + Geometria.DirecaoNoChao(ateLa) * Math.Max(0f, alcance);
            // No mesmo andar, a altura do destino varia com o que ele é: o chão, um objeto, uma pessoa.
            if (Math.Abs(destino.Z - _daqui.Z) > AndarDiferenteM && alcance < AlcanceAteODestinoM)
                _fim.Z = destino.Z;

            _faltam = new Queue<Vector3>(Geometria.PontosEmVolta(_daqui, PassoDosAneisM, RaioMaximoM, PontosPorAnel)
                .Skip(1)
                .Where(ponto => _usados.All(usado => Geometria.Distancia2D(ponto, usado) > MesmoPontoM)));
            Procurando = true;
        }

        /// <summary>True quando acabou. O ponto é o do menor caminho, ou null se não há volta livre.</summary>
        public bool Terminou(out Vector3? ponto)
        {
            ponto = null;
            if (!Procurando)
                return false;

            while (_testando.Count < PontosPorVez && _faltam.Count > 0)
                _testando.Add(new Candidato(_faltam.Dequeue()));

            foreach (Candidato candidato in _testando)
                candidato.Atualizar(_daqui, _fim, _pessoa);

            _livres.AddRange(_testando.Where(c => c.Livre));
            _testando.RemoveAll(c => c.Acabou);
            if (_testando.Count > 0 || _faltam.Count > 0)
                return false;

            Procurando = false;
            Candidato melhor = _livres
                .OrderBy(c => Geometria.Distancia2D(_daqui, c.Ponto) + Geometria.Distancia2D(c.Ponto, _fim))
                .FirstOrDefault(c => TemChao(c.Ponto));
            if (melhor == null)
                return true;

            _usados.Add(melhor.Ponto);
            ponto = melhor.Ponto;
            return true;
        }

        public void Cancelar()
        {
            Procurando = false;
            _testando.Clear();
            _livres.Clear();
            _faltam.Clear();
        }

        /// <summary>Destino novo: os pontos que não resolveram o de antes voltam a valer.</summary>
        public void Reiniciar()
        {
            Cancelar();
            _usados.Clear();
        }

        /// <summary>Sem isso, a volta poderia passar por um buraco ou pela beira de um telhado.</summary>
        private bool TemChao(Vector3 ponto) =>
            Terreno.TentarChao(ponto, out float chao) && Math.Abs(chao - Corpo.AlturaDosPes(_pessoa)) <= DegrauMaximoM;

        /// <summary>Um ponto em teste: primeiro o trecho até ele, e só se der, o dele até o fim.</summary>
        private sealed class Candidato
        {
            private TrechoAPe _trecho;
            private bool _noSegundo;

            public Candidato(Vector3 ponto) => Ponto = ponto;

            public Vector3 Ponto { get; }

            public bool Acabou { get; private set; }

            public bool Livre { get; private set; }

            public void Atualizar(Vector3 daqui, Vector3 fim, Entity ignorar)
            {
                if (_trecho == null)
                    _trecho = new TrechoAPe(daqui + Geometria.DirecaoNoChao(Ponto - daqui) * FolgaDoCorpoM, Ponto, ignorar);

                _trecho.Atualizar();
                if (!_trecho.Terminou)
                    return;

                if (_trecho.Livre && !_noSegundo)
                {
                    _noSegundo = true;
                    _trecho = new TrechoAPe(Ponto, fim, ignorar);
                    return;
                }

                Acabou = true;
                Livre = _trecho.Livre;
            }
        }

        /// <summary>Se uma pessoa passa andando reto: testa na altura do peito e na do joelho.</summary>
        private sealed class TrechoAPe
        {
            // Medidas a partir do meio do corpo, que é a posição que o jogo dá.
            private const float PeitoM = 0.2f;
            private const float JoelhoM = -0.45f;
            private const float RaioDoPeitoM = 0.35f;
            private const float RaioDoJoelhoM = 0.25f;

            private readonly TesteDeEspaco _peito;
            private readonly TesteDeEspaco _joelho;

            public TrechoAPe(Vector3 de, Vector3 ate, Entity ignorar)
            {
                _peito = Testar(de, ate, PeitoM, RaioDoPeitoM, ignorar);
                _joelho = Testar(de, ate, JoelhoM, RaioDoJoelhoM, ignorar);
            }

            public bool Terminou => _peito.Terminou && _joelho.Terminou;

            public bool Livre => _peito.Livre && _joelho.Livre;

            public void Atualizar()
            {
                _peito.Atualizar();
                _joelho.Atualizar();
            }

            private static TesteDeEspaco Testar(Vector3 de, Vector3 ate, float altura, float raio, Entity ignorar)
            {
                var subir = new Vector3(0f, 0f, altura);
                return new TesteDeEspaco(de + subir, ate + subir, raio, Obstaculos, ignorar);
            }
        }
    }
}

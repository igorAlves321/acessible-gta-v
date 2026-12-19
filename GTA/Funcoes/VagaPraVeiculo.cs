using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Procura em volta do jogador um espaço livre onde um modelo caiba: primeiro
    /// à frente, depois dos lados e atrás. Um lugar por vez, ao longo dos ticks.
    /// </summary>
    public sealed class VagaPraVeiculo
    {
        private const float Folga = 1.5f;
        private const float DesnivelAceito = 4f;
        private const float AlturaDoOlhar = 1.2f;
        private const float RaioDoOlhar = 0.3f;
        private const float RaioMinimoDoTeste = 0.3f;
        private const float RaioMaximoDoTeste = 1.2f;

        // O teste começa acima do chão pra guia e rampa leve não contarem como parede.
        private const float AlturaLivreDoChao = 0.5f;
        private const float AguaQueConta = 0.5f;

        private const IntersectFlags Paredes =
            IntersectFlags.Map | IntersectFlags.Objects | IntersectFlags.Vehicles;

        // Metros a mais, além do tamanho dos dois, quando os lugares colados não servem.
        private static readonly float[] DistanciasEmTerra = { 0f, 5f, 10f };
        private static readonly float[] DistanciasNaAgua = { 0f, 10f, 20f, 35f };

        // Quanto pra frente (X) e pra direita (Y) fica cada tentativa.
        private static readonly Vector2[] Lados =
        {
            new Vector2(1f, 0f),
            new Vector2(0.7f, 0.7f),
            new Vector2(0.7f, -0.7f),
            new Vector2(0f, 1f),
            new Vector2(0f, -1f),
            new Vector2(-1f, 0f),
        };

        private readonly Entity _corpo;
        private readonly bool _naAgua;
        private readonly Vector3 _origem;
        private readonly Vector3 _frente;
        private readonly Vector3 _direita;
        private readonly float _alturaDosPes;
        private readonly Vector3 _tamanho;
        private readonly float _alturaDaOrigem;
        private readonly Queue<Vector3> _tentativas = new Queue<Vector3>();
        private readonly List<TesteDeEspaco> _testes = new List<TesteDeEspaco>();
        private Vector3 _emTeste;

        public VagaPraVeiculo(Ped jogador, Model modelo)
        {
            _corpo = Corpo.De(jogador);
            _naAgua = BuscaDePouso.AndaNaAgua(modelo);
            _origem = _corpo.Position;
            _frente = Geometria.DirecaoNoChao(_corpo.ForwardVector);
            _direita = Geometria.ADireitaDe(_frente);
            _alturaDosPes = Corpo.AlturaDosPes(jogador);

            (Vector3 minimo, Vector3 maximo) = modelo.Dimensions;
            _tamanho = maximo - minimo;
            _alturaDaOrigem = -minimo.Z;
            MontarTentativas();
        }

        /// <summary>Testou todos os lugares e nenhum serviu.</summary>
        public bool Acabou => _tentativas.Count == 0 && _testes.Count == 0;

        /// <summary>Um passo da procura, por tick. Se achou, a posição já é a da origem do modelo.</summary>
        public bool Continuar(out Vector3 posicao)
        {
            posicao = _emTeste + new Vector3(0f, 0f, _alturaDaOrigem);
            if (_testes.Count == 0)
            {
                TestarProximoLugar();
                return false;
            }

            _testes.ForEach(t => t.Atualizar());
            if (!_testes.TrueForAll(t => t.Terminou))
                return false;

            bool livre = _testes.TrueForAll(t => t.Livre);
            _testes.Clear();
            return livre;
        }

        private void TestarProximoLugar()
        {
            if (_tentativas.Count == 0)
                return;

            _emTeste = _tentativas.Dequeue();
            if (!TentarBase(_emTeste, out float altura))
                return;

            _emTeste.Z = altura;
            TestarCaminho(_emTeste);
            TestarEspaco(_emTeste);
        }

        private void MontarTentativas()
        {
            (Vector3 minimo, Vector3 maximo) = _corpo.Model.Dimensions;
            Vector3 meuTamanho = maximo - minimo;

            foreach (float extra in _naAgua ? DistanciasNaAgua : DistanciasEmTerra)
            {
                foreach (Vector2 lado in Lados)
                {
                    float metades = Math.Abs(lado.X) * (meuTamanho.Y + _tamanho.Y) / 2f
                        + Math.Abs(lado.Y) * (meuTamanho.X + _tamanho.X) / 2f;
                    Vector3 rumo = _frente * lado.X + _direita * lado.Y;
                    _tentativas.Enqueue(_origem + rumo * (metades + Folga + extra));
                }
            }
        }

        /// <summary>Altura do chão, ou da água pra barco, se serve pro modelo.</summary>
        private bool TentarBase(Vector3 ponto, out float altura)
        {
            bool temAgua = Agua.TentarNivelSemOndas(ponto, out float agua);
            var acima = new Vector3(ponto.X, ponto.Y, _alturaDosPes + DesnivelAceito);
            bool temChao = Terreno.TentarChao(acima, out float chao);
            bool alagado = temAgua && (!temChao || agua - chao > AguaQueConta);

            altura = _naAgua ? agua : chao;
            if (_naAgua)
                return alagado;

            return temChao && !alagado && Math.Abs(chao - _alturaDosPes) <= DesnivelAceito;
        }

        /// <summary>Sem parede entre o jogador e a vaga, pra ele conseguir chegar.</summary>
        private void TestarCaminho(Vector3 vaga)
        {
            var olhos = new Vector3(_origem.X, _origem.Y, _alturaDosPes + AlturaDoOlhar);
            Testar(olhos, vaga + new Vector3(0f, 0f, AlturaDoOlhar), RaioDoOlhar, Paredes);
        }

        /// <summary>Uma cruz do tamanho do modelo, no comprimento e na largura, não encosta em nada.</summary>
        private void TestarEspaco(Vector3 vaga)
        {
            float raio = Numeros.Limitar(Math.Min(_tamanho.X, _tamanho.Z) / 2f, RaioMinimoDoTeste, RaioMaximoDoTeste);
            Vector3 meio = vaga + new Vector3(0f, 0f, AlturaLivreDoChao + raio);
            TestarBraco(meio, _frente, _tamanho.Y, raio);
            TestarBraco(meio, _direita, _tamanho.X, raio);
        }

        private void TestarBraco(Vector3 meio, Vector3 rumo, float comprimento, float raio)
        {
            Vector3 braco = rumo * Math.Max(comprimento / 2f - raio, 0.1f);
            Testar(meio - braco, meio + braco, raio, Paredes | IntersectFlags.Peds);
        }

        private void Testar(Vector3 de, Vector3 ate, float raio, IntersectFlags camadas)
        {
            _testes.Add(new TesteDeEspaco(de, ate, raio, camadas, _corpo));
        }
    }
}

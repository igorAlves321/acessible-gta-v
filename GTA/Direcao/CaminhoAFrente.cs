using System;
using System.Collections.Generic;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// A rua que o carro tem pela frente: os trechos do jogo, em sequência,
    /// seguindo sempre reto. Em cruzamento o mod não adivinha pra onde o jogador
    /// quer ir: se nada segue reto, o caminho acaba ali.
    ///
    /// Cada Atualizar faz poucas perguntas ao jogo, então o caminho cresce aos
    /// poucos, sem pesar num tick só.
    /// </summary>
    public sealed class CaminhoAFrente
    {
        private const int MaximoDeTrechos = 16;
        private const int TrechosNovosPorVez = 2;

        /// <summary>Dois trechos se ligam se as pontas estão a menos disso, em metros.</summary>
        private const float ToleranciaDaEmenda = 2f;
        private const float ToleranciaDeAltura = 3f;

        // Quanto a rua pode virar de um trecho pro outro e ainda ser a mesma, em graus.
        private const float ViradaMaximaNaRua = 80f;
        private const float ViradaMaximaNoCruzamento = 30f;
        private const float ViradaQueDispensaProcurarOutra = 15f;

        /// <summary>O jogo pode não ter carregado o resto da rua ainda: tenta de novo depois disso.</summary>
        private const int EsperaPraTentarDeNovoMs = 1000;

        // Onde procurar o próximo trecho, a partir da ponta do último: graus pra
        // direita e metros. Reto primeiro, porque quase sempre resolve.
        private static readonly (float Graus, float Metros)[] Procuras =
        {
            (0f, 12f), (0f, 4f), (40f, 10f), (-40f, 10f),
        };

        private readonly List<TrechoDePista> _trechos = new List<TrechoDePista>();
        private int _tentarDeNovoEm;

        /// <summary>O carro está mesmo num trecho conhecido, na altura e no rumo dele.</summary>
        public bool Confiavel => _trechos.Count > 0;

        public TrechoDePista Atual => _trechos[0];

        public IReadOnlyList<TrechoDePista> Trechos => _trechos;

        /// <summary>Já procurou a continuação do último trecho e não achou.</summary>
        public bool Acaba { get; private set; }

        public TrechoDePista Ultimo => _trechos[_trechos.Count - 1];

        public void Limpar()
        {
            _trechos.Clear();
            Acaba = false;
        }

        public void Atualizar(Vector3 posicao, Vector3 rumo, float alcance, int agora)
        {
            while (_trechos.Count > 1 && Atual.Avanco(posicao) > Atual.Comprimento)
                _trechos.RemoveAt(0);

            if (_trechos.Count == 0 || !Atual.Contem(posicao, rumo))
                Recomecar(posicao, rumo);

            if (Confiavel && DistanciaAteOFim(posicao) < alcance)
                Estender(agora);
        }

        /// <summary>Metros do carro até o fim do último trecho conhecido, pela rua.</summary>
        public float DistanciaAteOFim(Vector3 posicao)
        {
            return DistanciaAteOFimDo(_trechos.Count - 1, posicao);
        }

        /// <summary>Metros do carro até o fim de um trecho, pela rua.</summary>
        public float DistanciaAteOFimDo(int indice, Vector3 posicao)
        {
            float soma = -Atual.Avanco(posicao);
            for (int i = 0; i <= indice; i++)
                soma += _trechos[i].Comprimento;
            return soma;
        }

        /// <summary>
        /// Ponto da rua a tantos metros à frente, no lado pedido. O lado é calculado
        /// por trecho, porque o número de faixas muda. Devolve false se o caminho
        /// conhecido não chega até lá.
        /// </summary>
        public bool TentarPontoAFrente(Vector3 posicao, float metros, Func<TrechoDePista, float> lateral, out Vector3 ponto)
        {
            ponto = Vector3.Zero;
            float avanco = Atual.Avanco(posicao) + metros;
            foreach (TrechoDePista trecho in _trechos)
            {
                if (avanco <= trecho.Comprimento)
                {
                    ponto = trecho.Ponto(avanco, lateral(trecho));
                    return true;
                }

                avanco -= trecho.Comprimento;
            }

            return false;
        }

        private void Recomecar(Vector3 posicao, Vector3 rumo)
        {
            Limpar();
            _tentarDeNovoEm = 0;

            TrechoDePista trecho = TrechoDebaixo(posicao, rumo, posicao, true)
                ?? TrechoDebaixo(posicao, rumo, posicao, false)
                // O jogo mede pela distância até os nós: num trecho comprido, o mais perto pode ser o vizinho.
                ?? TrechoDebaixo(posicao, rumo, posicao + Geometria.DirecaoNoChao(rumo) * 15f, false);
            if (trecho == null)
                return;

            LeitorDePista.Detalhar(trecho);
            _trechos.Add(trecho);
        }

        private static TrechoDePista TrechoDebaixo(Vector3 posicao, Vector3 rumo, Vector3 procurarEm, bool soRuasPrincipais)
        {
            TrechoDePista trecho = LeitorDePista.TrechoMaisPerto(procurarEm, rumo, soRuasPrincipais);
            return trecho != null && trecho.Contem(posicao, rumo) ? trecho : null;
        }

        private void Estender(int agora)
        {
            if (Acaba && agora < _tentarDeNovoEm)
                return;

            for (int i = 0; i < TrechosNovosPorVez && _trechos.Count < MaximoDeTrechos; i++)
            {
                TrechoDePista proximo = ContinuacaoDe(Ultimo);
                Acaba = proximo == null;
                if (Acaba)
                {
                    _tentarDeNovoEm = agora + EsperaPraTentarDeNovoMs;
                    return;
                }

                LeitorDePista.Detalhar(proximo);
                _trechos.Add(proximo);
            }
        }

        /// <summary>O trecho que sai da ponta deste e vira menos.</summary>
        private static TrechoDePista ContinuacaoDe(TrechoDePista anterior)
        {
            float viradaMaxima = anterior.NoFim.HasFlag(PropriedadesDoNo.Cruzamento)
                ? ViradaMaximaNoCruzamento
                : ViradaMaximaNaRua;
            TrechoDePista melhor = null;
            float menorVirada = viradaMaxima;

            foreach (var (graus, metros) in Procuras)
            {
                Vector3 direcao = Geometria.DirecaoDoHeading(Geometria.HeadingDe(anterior.Rumo) - graus);
                TrechoDePista candidato = LeitorDePista.TrechoMaisPerto(anterior.Fim + direcao * metros, direcao, false);
                candidato = SaindoDaPonta(candidato, anterior);
                if (candidato == null)
                    continue;

                float virada = Math.Abs(Geometria.GrausPraDireita(anterior.Rumo, candidato.Rumo));
                if (virada > menorVirada)
                    continue;

                melhor = candidato;
                menorVirada = virada;
                if (virada <= ViradaQueDispensaProcurarOutra)
                    break;
            }

            return melhor;
        }

        /// <summary>Vira o candidato pra começar na ponta do anterior. Null se ele não se liga ali.</summary>
        private static TrechoDePista SaindoDaPonta(TrechoDePista candidato, TrechoDePista anterior)
        {
            if (candidato == null)
                return null;

            TrechoDePista virado = MesmoPonto(candidato.Inicio, anterior.Fim) ? candidato
                : MesmoPonto(candidato.Fim, anterior.Fim) ? candidato.Invertido()
                : null;
            return virado != null && !MesmoPonto(virado.Fim, anterior.Inicio) ? virado : null;
        }

        /// <summary>Os dois são o mesmo nó de rua?</summary>
        public static bool MesmoPonto(Vector3 a, Vector3 b)
        {
            return Geometria.Distancia2D(a, b) < ToleranciaDaEmenda && Math.Abs(a.Z - b.Z) < ToleranciaDeAltura;
        }
    }
}

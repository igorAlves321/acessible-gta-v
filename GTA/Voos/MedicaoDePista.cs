using System;
using System.Collections.Generic;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Confere uma pista no mapa de alturas do jogo, que vale no mapa inteiro sem
    /// precisar carregar o lugar: ela tem que ser plana, seca e sem prédio em
    /// toda a faixa por onde o avião corre. Se a posição estimada não passa,
    /// testa a faixa um pouco pro lado e um pouco girada. Uma tentativa por
    /// chamada, pra não pesar no tick.
    /// </summary>
    internal sealed class MedicaoDePista
    {
        private const float PassoAoLongo = 25f;

        /// <summary>Meia largura da faixa conferida: as asas de um avião pequeno, com folga.</summary>
        private const float MeiaLargura = 10f;

        /// <summary>Mais que isso de subida ou descida ao longo da pista, não é pista.</summary>
        private const float DesnivelMaximo = 3f;

        /// <summary>O mapa de alturas com prédios passa do chão mais que isso: tem algo construído ali.</summary>
        private const float ObstaculoQueConta = 4f;

        /// <summary>Água até esta altura abaixo do chão já conta, pela imprecisão do mapa de alturas.</summary>
        private const float MargemDaAgua = 0.5f;

        // Quanto mexer na estimativa, em metros pro lado e em graus. O primeiro de cada é ela mesma.
        private static readonly float[] Deslocamentos = { 0f, 20f, -20f, 40f, -40f, 60f, -60f };
        private static readonly float[] Giros = { 0f, 3f, -3f, 6f, -6f, 10f, -10f };

        private readonly SementeDePista _semente;
        private readonly IEnumerator<(Vector2 a, Vector2 b)> _candidatas;

        public MedicaoDePista(SementeDePista semente)
        {
            _semente = semente;
            _candidatas = Candidatas().GetEnumerator();
        }

        public bool Terminou { get; private set; }

        /// <summary>A pista conferida, com a altura do chão nas pontas, ou null se nenhuma passou.</summary>
        public Pista Resultado { get; private set; }

        public string Nome => _semente.Nome;

        /// <summary>Para de conferir sem resultado: a pista fica indisponível.</summary>
        public void Desistir() => Terminou = true;

        /// <summary>Testa uma posição. True quando terminou, achando ou não.</summary>
        public bool Continuar()
        {
            if (Terminou)
                return true;

            if (!_candidatas.MoveNext())
            {
                Terminou = true;
                Log.Info("Pista " + _semente.Nome + ": nenhuma posição passou no mapa de alturas.");
                return true;
            }

            (Vector2 a, Vector2 b) = _candidatas.Current;
            if (FaixaLivre(a, b, out float alturaA, out float alturaB))
            {
                Resultado = new Pista(_semente.Nome, new Vector3(a.X, a.Y, alturaA), new Vector3(b.X, b.Y, alturaB));
                Terminou = true;
                Log.Info("Pista " + _semente.Nome + " conferida: " + Resultado.Inicio + " até " + Resultado.Fim + ".");
            }

            return Terminou;
        }

        private IEnumerable<(Vector2, Vector2)> Candidatas()
        {
            Vector2 meio = (_semente.PontaA + _semente.PontaB) * 0.5f;
            Vector2 metade = (_semente.PontaB - _semente.PontaA) * 0.5f;

            foreach (float deslocamento in Deslocamentos)
            {
                foreach (float giro in Giros)
                {
                    Vector2 girada = Girar(metade, giro);
                    Vector2 lado = new Vector2(girada.Y, -girada.X);
                    lado.Normalize();
                    Vector2 centro = meio + lado * deslocamento;
                    yield return (centro - girada, centro + girada);
                }
            }
        }

        private static Vector2 Girar(Vector2 v, float graus)
        {
            double radianos = graus * Math.PI / 180.0;
            float cos = (float)Math.Cos(radianos);
            float sen = (float)Math.Sin(radianos);
            return new Vector2(v.X * cos - v.Y * sen, v.X * sen + v.Y * cos);
        }

        private static bool FaixaLivre(Vector2 a, Vector2 b, out float alturaA, out float alturaB)
        {
            Vector3 inicio = new Vector3(a.X, a.Y, 0f);
            Vector3 fim = new Vector3(b.X, b.Y, 0f);
            alturaA = Relevo.MaisBaixoEm(inicio);
            alturaB = Relevo.MaisBaixoEm(fim);

            Vector3 rumo = Geometria.DirecaoNoChao(fim - inicio);
            Vector3 lado = Geometria.ADireitaDe(rumo) * MeiaLargura;
            float comprimento = Geometria.Distancia2D(inicio, fim);
            for (float metros = 0f; metros <= comprimento; metros += PassoAoLongo)
            {
                Vector3 ponto = inicio + rumo * metros;
                if (!PontoLivre(ponto, alturaA) || !PontoLivre(ponto + lado, alturaA) || !PontoLivre(ponto - lado, alturaA))
                    return false;
            }

            return true;
        }

        private static bool PontoLivre(Vector3 ponto, float alturaDaPista)
        {
            float chao = Relevo.MaisBaixoEm(ponto);
            if (Math.Abs(chao - alturaDaPista) > DesnivelMaximo)
                return false;
            if (Relevo.MaisAltoEm(ponto) - chao > ObstaculoQueConta)
                return false;

            return !(Agua.TentarNivelSemOndas(new Vector3(ponto.X, ponto.Y, chao), out float agua)
                && agua > chao - MargemDaAgua);
        }
    }
}

using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// De onde um avião parado no chão decola: dali mesmo, se ele já está na
    /// pista, de nariz pro lado dela e com bastante pista à frente; senão, da
    /// cabeceira mais perto, aonde ele vai antes pelo chão.
    /// </summary>
    internal sealed class SaidaDaPista
    {
        /// <summary>Metade da largura de uma pista pequena, em metros: mais pro lado, o avião está na grama ou no pátio.</summary>
        private const float MeiaLarguraDaPista = 25f;

        /// <summary>Nariz mais torto que isso em relação à pista, em graus, e a corrida sairia da pista.</summary>
        private const float GrausDeAlinhado = 20f;

        /// <summary>Menos que essa fração da pista à frente, é melhor voltar pra cabeceira do que arriscar a corrida.</summary>
        private const float FracaoDaPistaAFrente = 0.5f;

        /// <summary>Mais longe que isso da cabeceira, em metros, o caminho pelo chão passa por hangar e pátio demais.</summary>
        private const float CaminhoMaximoNoChao = 1500f;

        private SaidaDaPista(Pista sentido, bool precisaIrAteACabeceira)
        {
            Sentido = sentido;
            PrecisaIrAteACabeceira = precisaIrAteACabeceira;
        }

        /// <summary>A pista no sentido da decolagem.</summary>
        public Pista Sentido { get; }

        public bool PrecisaIrAteACabeceira { get; }

        /// <summary>Onde o avião para antes de correr.</summary>
        public Vector3 PontoDePartida => Sentido.Ponto(ManobrasDeAviao.PartidaDepoisDaCabeceira);

        /// <summary>A saída por esta pista, ou null se o avião está longe demais dela pra ir pelo chão.</summary>
        public static SaidaDaPista Escolher(Pista pista, Vehicle aviao)
        {
            Vector3 aqui = aviao.Position;
            Vector3 nariz = Geometria.DirecaoNoChao(aviao.ForwardVector);
            Pista praFrente = Vector3.Dot(nariz, pista.Rumo) >= 0f ? pista : pista.Invertida();
            if (ProntoPraCorrer(praFrente, aqui, nariz))
                return new SaidaDaPista(praFrente, false);

            SaidaDaPista daCabeceira = new SaidaDaPista(pista.NoSentidoDe(aqui), true);
            return Geometria.Distancia2D(aqui, daCabeceira.PontoDePartida) <= CaminhoMaximoNoChao ? daCabeceira : null;
        }

        private static bool ProntoPraCorrer(Pista sentido, Vector3 aqui, Vector3 nariz)
        {
            Vector3 doInicio = Geometria.SemAltura(aqui - sentido.Inicio);
            float andado = Vector3.Dot(doInicio, sentido.Rumo);
            float deLado = Math.Abs(Vector3.Dot(doInicio, Geometria.ADireitaDe(sentido.Rumo)));
            bool naPista = andado >= 0f && andado <= sentido.Comprimento && deLado <= MeiaLarguraDaPista;

            return naPista
                && Math.Abs(Geometria.GrausPraDireita(nariz, sentido.Rumo)) <= GrausDeAlinhado
                && sentido.Comprimento - andado >= sentido.Comprimento * FracaoDaPistaAFrente;
        }
    }
}

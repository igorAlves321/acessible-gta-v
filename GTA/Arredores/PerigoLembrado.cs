using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Lembra o último perigo avisado, pra não repetir a fala enquanto o jogador
    /// continua ao lado dele. O ponto acompanha a beirada: quem anda ao longo
    /// dela não ouve tudo de novo a cada metro.
    /// </summary>
    internal sealed class PerigoLembrado
    {
        private const float RaioDoMesmoPerigo = 8f;

        /// <summary>Maior que o alcance das sondas, senão o perigo seria esquecido assim que fosse visto.</summary>
        private const float DistanciaParaEsquecer = 12f;

        /// <summary>A mesma beirada que ficou bem mais alta merece outra fala.</summary>
        private const float AumentoQueVale = 3f;

        private bool _tem;
        private Vector3 _ponto;
        private float _alturaAvisada;

        /// <summary>Guarda o perigo e diz se ele ainda não foi falado.</summary>
        public bool EhNovo(PerigoNoChao perigo)
        {
            bool mesmo = _tem
                && _ponto.DistanceTo(perigo.Ponto) <= RaioDoMesmoPerigo
                && perigo.Altura < _alturaAvisada + AumentoQueVale;

            _tem = true;
            _ponto = perigo.Ponto;
            if (!mesmo)
                _alturaAvisada = perigo.Altura;
            return !mesmo;
        }

        public void EsquecerSeLonge(Vector3 jogador)
        {
            if (_tem && _ponto.DistanceTo(jogador) > DistanciaParaEsquecer)
                _tem = false;
        }
    }
}

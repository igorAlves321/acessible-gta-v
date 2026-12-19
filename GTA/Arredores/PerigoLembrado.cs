using System.Collections.Generic;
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

        private readonly HashSet<TipoDePerigo> _tiposAvisados = new HashSet<TipoDePerigo>();
        private bool _tem;
        private Vector3 _ponto;
        private float _alturaAvisada;

        /// <summary>Guarda o perigo e diz se ele ainda não foi falado.</summary>
        public bool EhNovo(PerigoNoChao perigo)
        {
            bool perto = _tem && _ponto.DistanceTo(perigo.Ponto) <= RaioDoMesmoPerigo;
            if (!perto)
                _tiposAvisados.Clear();

            bool mesmo = perto && JaAvisou(perigo.Tipo) && perigo.Altura < _alturaAvisada + AumentoQueVale;

            _tem = true;
            _ponto = perigo.Ponto;
            if (!mesmo)
            {
                _alturaAvisada = perigo.Altura;
                _tiposAvisados.Add(perigo.Tipo);
            }

            return !mesmo;
        }

        /// <summary>Barranco não tem altura: quem já ouviu a queda não precisa ouvir o barranco dela, mas o contrário sim.</summary>
        private bool JaAvisou(TipoDePerigo tipo)
        {
            return _tiposAvisados.Contains(tipo)
                || (tipo == TipoDePerigo.Barranco && _tiposAvisados.Contains(TipoDePerigo.Queda));
        }

        public void EsquecerSeLonge(Vector3 jogador)
        {
            if (_tem && _ponto.DistanceTo(jogador) > DistanciaParaEsquecer)
                _tem = false;
        }
    }
}

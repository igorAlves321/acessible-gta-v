using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// As pistas conferidas no mapa do jogo. A conferência roda aos poucos, uma
    /// tentativa por tick, e só uma vez por sessão: o mapa de alturas não muda.
    /// </summary>
    internal sealed class PistasDoMapa
    {
        private readonly MedicaoDePista[] _medicoes =
            PistasConhecidas.Todas.Select(s => new MedicaoDePista(s)).ToArray();

        public bool Pronto => Array.TrueForAll(_medicoes, m => m.Terminou);

        /// <summary>A conferência parou por erro: a pista que falta não foi reprovada, só não foi conferida.</summary>
        public bool DeuErro { get; private set; }

        public int Quantas => _medicoes.Length;

        /// <summary>Um passo da conferência. Chame no tick até ficar pronto.</summary>
        public void Continuar()
        {
            MedicaoDePista medicao = Array.Find(_medicoes, m => !m.Terminou);
            medicao?.Continuar();
        }

        /// <summary>Deu erro na conferência: as que faltam ficam indisponíveis, sem tentar de novo a cada tick.</summary>
        public void Desistir()
        {
            DeuErro = true;
            Array.ForEach(_medicoes, m => m.Desistir());
        }

        /// <summary>Nome em português da pista de número tal, na ordem de PistasConhecidas.</summary>
        public string Nome(int indice) => _medicoes[indice].Nome;

        /// <summary>A pista conferida, ou null se ela não passou ou ainda não foi conferida.</summary>
        public Pista Conferida(int indice) => _medicoes[indice].Resultado;

        /// <summary>A pista conferida mais perto do ponto, ou null se nenhuma passou.</summary>
        public Pista MaisPerto(Vector3 ponto, Pista fora = null)
        {
            IEnumerable<Pista> boas = _medicoes.Select(m => m.Resultado)
                .Where(p => p != null && (fora == null || p.Nome != fora.Nome));
            return boas.OrderBy(p => p.DistanciaAte(ponto)).FirstOrDefault();
        }
    }
}

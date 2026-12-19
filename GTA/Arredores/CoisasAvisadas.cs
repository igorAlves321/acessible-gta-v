using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Escolhe a coisa mais perto que ainda não foi falada, e lembra das faladas
    /// enquanto o jogador continuar por ali.
    /// </summary>
    internal sealed class CoisasAvisadas
    {
        private readonly float _raio;
        private HashSet<int> _avisadas = new HashSet<int>();

        /// <param name="raio">Até que distância, em metros, uma coisa é avisada.</param>
        public CoisasAvisadas(float raio)
        {
            _raio = raio;
        }

        /// <summary>Raio da busca. Maior que o do aviso, pra quem fica no limite não ouvir de novo.</summary>
        public float RaioDaBusca => _raio * 2f;

        /// <summary>A mais perto ainda não falada, ou null.</summary>
        /// <param name="porPerto">Tudo o que existe dentro de RaioDaBusca.</param>
        public Prop MaisPertoNova(IEnumerable<Prop> porPerto, Vector3 jogador)
        {
            List<Prop> coisas = porPerto.ToList();
            _avisadas = new HashSet<int>(coisas.Select(coisa => coisa.Handle).Where(_avisadas.Contains));

            return coisas
                .Where(coisa => !_avisadas.Contains(coisa.Handle) && coisa.Position.DistanceTo(jogador) <= _raio)
                .OrderBy(coisa => coisa.Position.DistanceTo(jogador))
                .FirstOrDefault();
        }

        public void MarcarAvisada(Prop coisa) => _avisadas.Add(coisa.Handle);
    }
}

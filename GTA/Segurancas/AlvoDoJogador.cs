using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Quem o jogador quer atacar. Quem joga sem ver mira, solta e só depois abre o
    /// menu: por isso vale a última pessoa que esteve na mira há pouco. Sem ela, o
    /// inimigo mais perto que não é da polícia: atacar a polícia sem ter mirado nela
    /// só aumentaria o nível de procurado.
    /// </summary>
    internal sealed class AlvoDoJogador
    {
        private const int IntervaloDaLeituraMs = 250;

        /// <summary>Quanto tempo a última pessoa mirada continua valendo como alvo.</summary>
        private const int LembrancaDaMiraMs = 15000;

        private readonly Func<Ped> _naMira;
        private readonly Intervalo _leitura = new Intervalo(IntervaloDaLeituraMs);
        private Ped _mirado;
        private int _miradoEm;

        /// <param name="naMira">Quem está na mira agora, ou null.</param>
        public AlvoDoJogador(Func<Ped> naMira)
        {
            _naMira = naMira;
        }

        public void Observar(int agora)
        {
            if (!_leitura.Passou(agora))
                return;

            Ped pessoa = _naMira();
            if (pessoa == null)
                return;

            _mirado = pessoa;
            _miradoEm = agora;
        }

        /// <param name="podeSer">Tira da escolha quem não pode ser atacado, como os próprios seguranças.</param>
        /// <param name="inimigos">Do mais perto pro mais longe.</param>
        /// <returns>O alvo, ou null se não há nenhum.</returns>
        public Ped Escolher(Func<Ped, bool> podeSer, IReadOnlyList<Ped> inimigos, int agora)
        {
            if (_mirado != null && agora - _miradoEm <= LembrancaDaMiraMs && Valido(_mirado) && podeSer(_mirado))
                return _mirado;

            foreach (Ped inimigo in inimigos)
            {
                if (Valido(inimigo) && podeSer(inimigo) && !Pessoas.EhDaLei(inimigo))
                    return inimigo;
            }

            return null;
        }

        public void Esquecer() => _mirado = null;

        private static bool Valido(Ped pessoa)
        {
            Ped eu = Game.Player.Character;
            return pessoa.Exists() && !pessoa.IsDead && pessoa != eu;
        }
    }
}

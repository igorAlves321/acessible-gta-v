using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Quanto de uma substância ainda está fazendo efeito, guardado como o
    /// momento em que o efeito acaba. Cada dose empurra esse momento pra frente,
    /// e o estágio sai só do tempo que falta: assim ele cai sozinho e sempre
    /// chega a zero. Não fala nem mexe no jogo.
    /// </summary>
    public sealed class Medidor
    {
        private const int MsPorSegundo = 1000;

        private readonly int _msPorEstagio;
        private readonly int _estagios;
        private int _acabaEm;

        /// <param name="msPorEstagio">Quanto tempo de efeito vale cada estágio.</param>
        /// <param name="estagios">O estágio mais alto. O medidor não guarda mais que isso.</param>
        public Medidor(int msPorEstagio, int estagios)
        {
            _msPorEstagio = msPorEstagio;
            _estagios = estagios;
        }

        /// <summary>Soma uma dose, sem passar do estágio mais alto.</summary>
        public void Somar(int efeitoMs, int agora)
        {
            int comeco = Math.Max(_acabaEm, agora);
            int teto = agora + _estagios * _msPorEstagio;
            _acabaEm = Math.Min(comeco + efeitoMs, teto);
        }

        /// <summary>De 0 (nada) até o mais alto. Um estágio começado conta inteiro.</summary>
        public int EstagioEm(int agora)
        {
            int falta = _acabaEm - agora;
            return falta <= 0 ? 0 : Math.Min(_estagios, (falta + _msPorEstagio - 1) / _msPorEstagio);
        }

        public int SegundosPraPassar(int agora) => Math.Max(0, (_acabaEm - agora) / MsPorSegundo);

        public void Zerar() => _acabaEm = 0;
    }
}

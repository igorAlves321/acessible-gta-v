using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Tira de ré o carro que ficou preso numa parede ou num poste. Dar a tarefa de novo só
    /// empurraria a parede outra vez. Não fala nada: quem usa avisa e, no fim, manda seguir.
    /// </summary>
    internal sealed class SaidaDeRe
    {
        /// <summary>Código da ação de dar ré, reto.</summary>
        private const int AcaoDeRe = 22;
        private const int DuracaoMs = 1500;

        /// <summary>Se a ré curta não tirou o carro dali, vai mais longe.</summary>
        private const int DuracaoLongaMs = 3000;

        private readonly DetectorDeEmpacado _empacado;
        private readonly Tentativas _tentativas = new Tentativas(int.MaxValue);
        private int _ate;

        /// <param name="empacadoMs">Quanto tempo no mesmo lugar conta como preso.</param>
        /// <param name="raioDoMesmoLugar">Em metros.</param>
        public SaidaDeRe(int empacadoMs, float raioDoMesmoLugar)
        {
            _empacado = new DetectorDeEmpacado(empacadoMs, raioDoMesmoLugar);
        }

        public bool EmAndamento(int agora) => agora < _ate;

        public void Reiniciar(Vector3 aqui, int agora)
        {
            _ate = 0;
            _tentativas.Reiniciar(aqui);
            _empacado.Reiniciar(aqui, agora);
        }

        /// <summary>Parado aqui não é preso: começa a contar de agora.</summary>
        public void Desculpar(Vector3 aqui, int agora) => _empacado.Reiniciar(aqui, agora);

        /// <summary>Preso há tempo bastante: começa a ré. A tarefa de dirigir que ele tinha acaba.</summary>
        public bool Tentar(Ped motorista, Vehicle veiculo, int agora)
        {
            if (!_empacado.Empacou(veiculo.Position, agora))
                return false;

            _tentativas.PodeTentar(veiculo.Position);
            int duracao = _tentativas.Repetindo ? DuracaoLongaMs : DuracaoMs;
            _ate = agora + duracao;
            _empacado.Reiniciar(veiculo.Position, _ate);
            Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, motorista, veiculo, AcaoDeRe, duracao);
            return true;
        }
    }
}

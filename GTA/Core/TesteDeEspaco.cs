using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Pergunta ao jogo se um trecho está livre. A resposta pode chegar alguns
    /// frames depois: lance uma vez e consulte a cada tick. Na dúvida (o jogo não
    /// respondeu), conta como ocupado. Pra acompanhar uma parede, use a Sonda.
    /// </summary>
    public sealed class TesteDeEspaco
    {
        private const int EsperaMaximaMs = 500;

        private readonly ShapeTestHandle _pedido;
        private readonly int _lancadoEm;

        public TesteDeEspaco(Vector3 de, Vector3 ate, float raio, IntersectFlags camadas, Entity ignorar)
        {
            _pedido = ShapeTest.StartTestCapsule(de, ate, raio, camadas, ignorar, ShapeTestOptions.Default);
            _lancadoEm = Game.GameTime;
            Terminou = _pedido.IsRequestFailed;
        }

        public bool Terminou { get; private set; }

        /// <summary>Só vale depois que terminou.</summary>
        public bool Livre { get; private set; }

        public void Atualizar()
        {
            if (Terminou)
                return;

            ShapeTestStatus status = _pedido.GetResult(out ShapeTestResult resultado);
            if (status == ShapeTestStatus.NotReady)
            {
                Terminou = Game.GameTime - _lancadoEm > EsperaMaximaMs;
                return;
            }

            Terminou = true;
            Livre = status == ShapeTestStatus.Ready && !resultado.DidHit;
        }
    }
}

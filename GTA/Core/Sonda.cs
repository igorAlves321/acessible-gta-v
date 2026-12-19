using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Um "raio grosso" (cápsula) lançado no mundo pra achar parede, poste,
    /// cerca... O resultado do jogo pode chegar só no frame seguinte, então a
    /// sonda guarda o pedido e confere a cada chamada, sem travar o tick.
    ///
    /// Uso: chame Atualizar() a cada varredura. Ele recolhe o resultado do
    /// pedido anterior (se já chegou) e lança um novo. Distancia sempre tem a
    /// última leitura que chegou.
    /// </summary>
    public sealed class Sonda
    {
        /// <summary>O jogo não respondeu nesse tempo: o pedido é descartado.</summary>
        private const int EsperaMaximaMs = 500;

        private ShapeTestHandle _pedido;
        private bool _aguardando;
        private int _lancadaEm;

        /// <summary>Distância até a batida, ou -1 se não bateu em nada (ou ainda não leu).</summary>
        public float Distancia { get; private set; } = -1f;

        public Vector3 PontoDaBatida { get; private set; }

        public Vector3 NormalDaBatida { get; private set; }

        /// <summary>Game.GameTime da última leitura que chegou. Zero = nunca leu.</summary>
        public int LidaEm { get; private set; }

        private Vector3 _origem;

        /// <summary>Tem pedido lançado esperando resposta do jogo.</summary>
        public bool Aguardando => _aguardando;

        /// <summary>Recolhe o resultado pendente e, se estiver livre, lança outro.</summary>
        public void Atualizar(Vector3 origem, Vector3 direcao, float alcance, float raio,
            IntersectFlags camadas, Entity ignorar)
        {
            Recolher();
            Lancar(origem, direcao, alcance, raio, camadas, ignorar);
        }

        /// <summary>Lança um pedido, se não tiver outro esperando.</summary>
        public void Lancar(Vector3 origem, Vector3 direcao, float alcance, float raio,
            IntersectFlags camadas, Entity ignorar)
        {
            if (_aguardando)
                return;

            _origem = origem;
            Vector3 fim = origem + direcao * alcance;
            Entity excluir = ignorar != null && ignorar.Exists() ? ignorar : null;
            _pedido = ShapeTest.StartTestCapsule(origem, fim, raio, camadas, excluir, ShapeTestOptions.Default);
            if (_pedido.IsRequestFailed)
                return; // o jogo tem um limite de pedidos ao mesmo tempo; tenta na próxima

            _aguardando = true;
            _lancadaEm = Game.GameTime;
            Recolher(); // às vezes já vem pronto no mesmo frame
        }

        /// <summary>Esquece a leitura e o pedido (ao sair do carro, por exemplo).</summary>
        public void Zerar()
        {
            _aguardando = false;
            Distancia = -1f;
            LidaEm = 0;
        }

        /// <summary>Lê o resultado do pedido, se já chegou.</summary>
        public void Recolher()
        {
            if (!_aguardando)
                return;

            ShapeTestStatus status = _pedido.GetResult(out ShapeTestResult resultado);
            if (status == ShapeTestStatus.NotReady)
            {
                if (Game.GameTime - _lancadaEm > EsperaMaximaMs)
                    _aguardando = false;
                return;
            }

            _aguardando = false;
            if (status != ShapeTestStatus.Ready)
                return;

            LidaEm = Game.GameTime;
            if (!resultado.DidHit)
            {
                Distancia = -1f;
                return;
            }

            // Normal que não tem tamanho 1 é lixo de memória, não batida de verdade.
            Vector3 normal = resultado.SurfaceNormal;
            float tamanho = normal.Length();
            if (tamanho < 0.9f || tamanho > 1.1f)
            {
                Distancia = -1f;
                return;
            }

            PontoDaBatida = resultado.HitPosition;
            NormalDaBatida = normal;
            Distancia = (PontoDaBatida - _origem).Length();
        }
    }
}

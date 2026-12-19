using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Um "raio grosso" (cápsula) lançado no mundo pra achar parede, poste,
    /// cerca... O resultado do jogo pode chegar só no frame seguinte, então a
    /// sonda guarda o pedido e confere a cada chamada, sem travar o tick.
    ///
    /// Uso: chame Atualizar() a cada varredura, que lança um pedido novo, e
    /// Recolher() TODO frame: o jogo descarta o pedido que passa um frame sem
    /// ser conferido. Distancia sempre tem a última leitura que chegou.
    /// </summary>
    public sealed class Sonda
    {
        /// <summary>O jogo não respondeu nesse tempo: o pedido é descartado.</summary>
        private const int EsperaMaximaMs = 500;

        /// <summary>Leitura mais velha que isso não diz mais onde a parede está.</summary>
        private const int ValidadeDaLeituraMs = 600;

        /// <summary>O que conta como parede: o mapa e os objetos (pessoas e veículos vêm da lista do jogo).</summary>
        public const IntersectFlags CamadasDeParede = IntersectFlags.Map | IntersectFlags.Objects;

        private ShapeTestHandle _pedido;
        private bool _aguardando;
        private int _lancadaEm;
        private Vector3 _origem;

        /// <summary>Distância até a batida, ou -1 se não bateu em nada (ou ainda não leu).</summary>
        public float Distancia { get; private set; } = -1f;

        /// <summary>
        /// O jogo respondeu que não há nada no caminho. Diferente de Distancia
        /// negativa, que também pode ser falta de resposta.
        /// </summary>
        public bool NaoBateu { get; private set; }

        public Vector3 PontoDaBatida { get; private set; }

        public Vector3 NormalDaBatida { get; private set; }

        /// <summary>Game.GameTime da última leitura que chegou. Zero = nunca leu.</summary>
        public int LidaEm { get; private set; }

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
            NaoBateu = false;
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
            NaoBateu = !resultado.DidHit;
            if (NaoBateu)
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

        /// <summary>
        /// A sonda bateu em algo que bloqueia o caminho? Chão e rampa (superfície
        /// virada pra cima) não contam, nem teto e marquise bem acima da cabeça,
        /// nem leitura velha.
        /// </summary>
        public bool BateuEmObstaculo(float alturaDosPes)
        {
            if (Distancia < 0f || LidaEm == 0 || Game.GameTime - LidaEm > ValidadeDaLeituraMs)
                return false;

            bool chaoOuRampa = NormalDaBatida.Z > 0.7f;
            bool tetoAlto = PontoDaBatida.Z - alturaDosPes > 2.4f && Math.Abs(NormalDaBatida.Z) > 0.85f;
            return !chaoOuRampa && !tetoAlto;
        }
    }
}

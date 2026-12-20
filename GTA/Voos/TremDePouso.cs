using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Mantém o trem de pouso do avião do piloto automático na posição que o
    /// piloto pediu. O piloto só diz onde quer o trem; a cada conferência esta
    /// classe lê o jogo uma vez, manda a ordem se o trem está do lado errado e
    /// fala quando algo sai do esperado, porque o jogador não tem outro jeito
    /// de saber disso antes da pista.
    /// </summary>
    internal sealed class TremDePouso
    {
        /// <summary>Prazo folgado pra descer: passou disso ainda do lado de cima, o trem não obedeceu.</summary>
        private const int PrazoPraDescerMs = 10000;

        private Vehicle _aviao;

        /// <summary>Null enquanto o piloto não pediu nada: o trem fica como o jogador deixou.</summary>
        private bool? _querEmbaixo;

        private int _pedidoEm;
        private bool _ordemDada;
        private bool _falouQuebrado;
        private bool _falouAtraso;

        public void Comecar(Vehicle aviao)
        {
            _aviao = aviao;
            _querEmbaixo = null;
            _falouQuebrado = false;
        }

        /// <summary>Pede o trem embaixo. True se ele estava em cima e vai descer agora, pra o piloto contar.</summary>
        public bool PedirEmbaixo() => Pedir(true);

        public void PedirEmCima() => Pedir(false);

        /// <summary>Chame a cada meio segundo, mais ou menos.</summary>
        public void Conferir()
        {
            if (_aviao == null || !_aviao.Exists())
                return;

            EstadoDoTrem estado = LeituraDoTrem.De(_aviao);
            if (estado == EstadoDoTrem.Quebrado)
            {
                FalarQuebrado();
                return;
            }

            if (_querEmbaixo == null || !LeituraDoTrem.LongeDe(estado, _querEmbaixo.Value))
                return;

            if (!_ordemDada)
            {
                _ordemDada = true;
                Log.Info("Trem de pouso: pedido " + (_querEmbaixo.Value ? "embaixo" : "em cima") + ", lido " + estado + ".");
                OrdemDoTrem.Dar(_aviao, _querEmbaixo.Value);
                return;
            }

            if (_querEmbaixo.Value && !_falouAtraso && Game.GameTime - _pedidoEm > PrazoPraDescerMs)
                FalarQueNaoDesceu(estado);
        }

        private bool Pedir(bool embaixo)
        {
            if (_aviao == null || !_aviao.Exists())
                return false;

            _querEmbaixo = embaixo;
            _pedidoEm = Game.GameTime;
            _ordemDada = false;
            _falouAtraso = false;

            bool vaiMudar = LeituraDoTrem.LongeDe(LeituraDoTrem.De(_aviao), embaixo);

            // A ordem sai já, e não meio segundo depois: na aproximação, cada segundo do trem conta.
            Conferir();
            return vaiMudar;
        }

        private void FalarQuebrado()
        {
            if (_falouQuebrado)
                return;

            _falouQuebrado = true;
            Log.Info("Trem de pouso quebrado, lido " + _aviao.LandingGearState + ".");
            Fala.Pedir(Texto.De("Atenção: o trem de pouso está quebrado."), PrioridadeDaFala.Critica);
        }

        private void FalarQueNaoDesceu(EstadoDoTrem estado)
        {
            _falouAtraso = true;
            Log.Info("Trem de pouso: passou o prazo e continua " + estado + ".");
            Fala.Pedir(Texto.De("Atenção: o trem de pouso não desceu. Está {0}.", MenuDoVeiculo.TremDePouso(_aviao)),
                PrioridadeDaFala.Critica);
        }
    }
}

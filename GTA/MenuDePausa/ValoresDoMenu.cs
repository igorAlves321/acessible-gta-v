using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// O valor de cada opção enquanto o menu está aberto. O jogo só grava ao
    /// fechar o menu, então a conta parte do valor gravado e segue os toques do
    /// jogador. Depois de fechar, ela é conferida com o que o jogo gravou.
    /// </summary>
    internal sealed class ValoresDoMenu
    {
        private readonly Dictionary<OpcaoDoJogo, int> _mexidas = new Dictionary<OpcaoDoJogo, int>();

        // Nas que o mod só lê: o que estava gravado quando o jogador mexeu nela.
        private readonly Dictionary<OpcaoDoMenu, string> _gravadoAoMexer = new Dictionary<OpcaoDoMenu, string>();
        private bool _desconfiado;

        public void Reiniciar()
        {
            _mexidas.Clear();
            _gravadoAoMexer.Clear();
            _desconfiado = false;
        }

        /// <summary>O jogador restaurou os padrões: até fechar o menu não dá pra saber mais nada.</summary>
        public void Desconfiar()
        {
            _mexidas.Clear();
            _desconfiado = true;
        }

        /// <summary>O valor como se fala, ou null se não dá pra saber.</summary>
        public string TextoDe(OpcaoDoMenu opcao)
        {
            if (!(opcao is OpcaoDoJogo contada))
                return _desconfiado ? null : TextoSoLido(opcao);

            int? posicao = PosicaoDe(contada);
            return posicao == null ? null : contada.TextoDe(posicao.Value);
        }

        /// <summary>O jogador mexeu numa opção que o mod só lê: até o jogo gravar, o valor dela é o de antes.</summary>
        public void Mexer(OpcaoDoMenu opcao)
        {
            if (!_gravadoAoMexer.ContainsKey(opcao))
                _gravadoAoMexer[opcao] = opcao.TextoGravado();
        }

        private string TextoSoLido(OpcaoDoMenu opcao)
        {
            string gravado = opcao.TextoGravado();
            if (gravado == null || !_gravadoAoMexer.TryGetValue(opcao, out string antes))
                return gravado;
            if (gravado == antes)
                return Texto.De("{0}, antes de você mexer", gravado);

            _gravadoAoMexer.Remove(opcao);
            return gravado;
        }

        /// <summary>True se cada toque nela vira um passo na conta.</summary>
        public bool SegueOsToques(OpcaoDoMenu opcao) => opcao is OpcaoDoJogo contada && PosicaoDe(contada) != null;

        /// <summary>Só pra opção em que SegueOsToques é true.</summary>
        public void Andar(OpcaoDoMenu opcao, int direcao)
        {
            var contada = (OpcaoDoJogo)opcao;
            _mexidas[contada] = contada.Andar(PosicaoDe(contada).Value, direcao);
        }

        /// <summary>As opções em que a conta não bateu com o que o jogo gravou, já com o valor certo.</summary>
        public List<string> Conferir()
        {
            var erradas = new List<string>();
            foreach (var mexida in _mexidas)
            {
                int? gravada = mexida.Key.PosicaoGravada();
                if (gravada != null && gravada != mexida.Value)
                    erradas.Add(mexida.Key.Nome + ": " + mexida.Key.TextoDe(gravada.Value));
            }

            return erradas;
        }

        private int? PosicaoDe(OpcaoDoJogo opcao)
        {
            if (_desconfiado)
                return null;

            return _mexidas.TryGetValue(opcao, out int posicao) ? posicao : opcao.PosicaoGravada();
        }
    }
}

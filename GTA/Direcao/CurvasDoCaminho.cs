using System.Collections.Generic;
using System.Linq;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// As curvas fortes do caminho e a que o carro está fazendo agora. O caminho
    /// esquece os nós que ficam pra trás, e o resto de uma curva parece mais
    /// fraco do que ela é. Por isso a curva em andamento vale inteira até o último nó.
    /// </summary>
    public sealed class CurvasDoCaminho
    {
        private List<CurvaAFrente> _aFrente = new List<CurvaAFrente>();

        public CurvaAFrente EmAndamento { get; private set; }

        public void Limpar()
        {
            _aFrente.Clear();
            EmAndamento = null;
        }

        public void Atualizar(CaminhoAFrente caminho, Vector3 posicao)
        {
            if (!caminho.Confiavel)
            {
                Limpar();
                return;
            }

            _aFrente = CurvaAFrente.Achar(caminho, posicao);
            bool acabou = EmAndamento != null && !caminho.Trechos.Any(t => CaminhoAFrente.MesmoPonto(t.Fim, EmAndamento.UltimoNo));
            if (acabou)
                EmAndamento = null;

            CurvaAFrente debaixo = _aFrente.FirstOrDefault(c => c.Distancia <= 0f);
            if (debaixo != null && (EmAndamento == null || CresceuNoFim(debaixo)))
                EmAndamento = debaixo;
        }

        /// <summary>A que pede a freada mais forte agora. Null se nenhuma pede.</summary>
        public CurvaAFrente MaisUrgente(float velocidade)
        {
            CurvaAFrente maisUrgente = EmAndamento != null && EmAndamento.FreadaNecessaria(velocidade) > 0f ? EmAndamento : null;
            foreach (CurvaAFrente curva in _aFrente)
            {
                if (curva.FreadaNecessaria(velocidade) > (maisUrgente?.FreadaNecessaria(velocidade) ?? 0f))
                    maisUrgente = curva;
            }

            return maisUrgente;
        }

        /// <summary>O jogo carregou mais rua, e a curva de agora vai mais longe do que parecia.</summary>
        private bool CresceuNoFim(CurvaAFrente debaixo)
        {
            return debaixo.MesmaCurva(EmAndamento) && !CaminhoAFrente.MesmoPonto(debaixo.UltimoNo, EmAndamento.UltimoNo)
                && debaixo.VelocidadeSegura <= EmAndamento.VelocidadeSegura;
        }
    }

    /// <summary>Curvas já faladas, pra cada uma ser anunciada uma vez só.</summary>
    public sealed class CurvasAnunciadas
    {
        private const int Lembradas = 4;

        private readonly List<CurvaAFrente> _curvas = new List<CurvaAFrente>();

        /// <summary>True só na primeira vez que esta curva aparece.</summary>
        public bool EhNova(CurvaAFrente curva)
        {
            bool conhecida = _curvas.Any(c => c.MesmaCurva(curva));

            // Guarda também a versão de agora: ela pode ter nós que a antiga não tinha.
            if (!_curvas.Contains(curva))
            {
                _curvas.RemoveAll(c => c.MesmaCurva(curva) && c.UltimoNo == curva.UltimoNo);
                _curvas.Add(curva);
            }

            if (_curvas.Count > Lembradas)
                _curvas.RemoveAt(0);
            return !conhecida;
        }

        public void Limpar() => _curvas.Clear();
    }
}

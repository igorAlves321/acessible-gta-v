using System.Collections.Generic;
using System.Linq;

namespace GtaAcessivel
{
    /// <summary>Ajuda e Diálogos do Resumo: os últimos textos, do mais novo pro mais velho.</summary>
    internal sealed class TextosDoResumo : ConteudoDoMenu
    {
        private const int QuantosAoFocar = 3;

        private readonly IReadOnlyList<string> _textos;
        private readonly string _vazio;
        private int _posicao;

        public TextosDoResumo(IReadOnlyList<string> textos, string vazio)
        {
            _textos = textos;
            _vazio = vazio;
        }

        public override string AoFocar()
        {
            if (_textos.Count == 0)
                return Texto.De(_vazio);

            string ultimos = string.Join(" ", _textos.Take(QuantosAoFocar));
            return _textos.Count <= QuantosAoFocar
                ? Texto.De("Do mais novo pro mais velho: {0}", ultimos)
                : Texto.De("Os {0} mais novos, de {1}: {2}", QuantosAoFocar, _textos.Count, ultimos);
        }

        public override string AoEntrar(int agora)
        {
            _posicao = 0;
            return _textos.Count == 0 ? Texto.De(_vazio) : TextoDaPosicao();
        }

        public override string Andar(int direcao)
        {
            if (_textos.Count == 0)
                return Texto.De(_vazio);

            _posicao = Numeros.Limitar(_posicao + direcao, 0, _textos.Count - 1);
            return TextoDaPosicao();
        }

        private string TextoDaPosicao() =>
            _textos[_posicao] + " " + Texto.De("{0} de {1}", _posicao + 1, _textos.Count);
    }
}

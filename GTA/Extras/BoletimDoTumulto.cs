using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>Os números do tumulto num momento.</summary>
    public struct NumerosDoTumulto
    {
        /// <summary>Brigas acontecendo agora (cada uma com duas pessoas).</summary>
        public int Brigas;

        public int Caidos;
        public int Armados;

        /// <summary>Metros até a briga mais perto, ou negativo se não tem briga.</summary>
        public float BrigaMaisPerto;
    }

    /// <summary>
    /// Decide quando o tumulto merece uma novidade falada ("Novidade no
    /// tumulto: 2 pessoas no chão, 3 brigas em andamento") e monta o texto. Só
    /// fala quando um número muda, e com um bom espaço entre uma e outra.
    /// </summary>
    public sealed class BoletimDoTumulto
    {
        // As brigas são conferidas de 2 em 2 segundos e o número delas sobe e desce o tempo todo.
        // 40 segundos dá tempo de uma briga começar e acabar, então o número dito ainda vale
        // quando chega ao ouvido, e quem está jogando fica com o silêncio pra ouvir a rua.
        private const int IntervaloMinimoMs = 40000;

        /// <summary>A briga mais perto só conta como mudança quando muda de faixa, de tantos em tantos metros.</summary>
        private const float FaixaDaBrigaMaisPerto = 25f;

        private NumerosDoTumulto _falado;
        private bool _temFalado;
        private int _faladoEm;

        /// <summary>True se os números mudaram desde o último boletim e já passou o intervalo.</summary>
        public bool Merece(NumerosDoTumulto agoraNumeros, ComentarioDoTumulto nivel, int agora)
        {
            if (nivel == ComentarioDoTumulto.Desligado || agora - _faladoEm < IntervaloMinimoMs)
                return false;

            // O primeiro só guarda: o começo do tumulto já foi falado.
            if (!_temFalado)
            {
                Lembrar(agoraNumeros, agora);
                return false;
            }

            bool mudou = agoraNumeros.Brigas != _falado.Brigas || agoraNumeros.Caidos != _falado.Caidos;
            if (nivel == ComentarioDoTumulto.Detalhado)
                mudou |= agoraNumeros.Armados != _falado.Armados
                    || Faixa(agoraNumeros.BrigaMaisPerto) != Faixa(_falado.BrigaMaisPerto);
            return mudou;
        }

        /// <summary>Guarda o que foi falado. Chame quando a fala sair de verdade.</summary>
        public void Lembrar(NumerosDoTumulto falado, int agora)
        {
            _falado = falado;
            _temFalado = true;
            _faladoEm = agora;
        }

        public void Zerar()
        {
            _temFalado = false;
            _faladoEm = 0;
        }

        /// <summary>
        /// "Novidade no tumulto: 2 pessoas no chão, 3 brigas em andamento, 1 com arma
        /// de fogo, a mais próxima: Homem, 12 metros, à esquerda." Quem caiu vem
        /// primeiro, porque é o que mais muda o que o jogador faz.
        /// </summary>
        /// <param name="brigaMaisPerto">Quem e onde, já falado; só entra no detalhado.</param>
        public static string Montar(NumerosDoTumulto numeros, ComentarioDoTumulto nivel, string brigaMaisPerto)
        {
            var partes = new List<string>();
            if (numeros.Caidos > 0)
                partes.Add(numeros.Caidos == 1 ? Texto.De("1 pessoa no chão")
                    : Texto.De("{0} pessoas no chão", numeros.Caidos));

            partes.Add(numeros.Brigas == 0 ? Texto.De("nenhuma briga agora")
                : numeros.Brigas == 1 ? Texto.De("1 briga em andamento")
                : Texto.De("{0} brigas em andamento", numeros.Brigas));

            if (nivel == ComentarioDoTumulto.Detalhado)
            {
                if (numeros.Armados > 0)
                    partes.Add(Texto.De("{0} com arma de fogo", numeros.Armados));
                if (numeros.BrigaMaisPerto >= 0f && !string.IsNullOrEmpty(brigaMaisPerto))
                    partes.Add(Texto.De("a mais próxima: {0}", brigaMaisPerto));
            }

            return Texto.De("Novidade no tumulto: {0}.", string.Join(", ", partes));
        }

        private static int Faixa(float metros) => metros < 0f ? -1 : (int)(metros / FaixaDaBrigaMaisPerto);
    }
}

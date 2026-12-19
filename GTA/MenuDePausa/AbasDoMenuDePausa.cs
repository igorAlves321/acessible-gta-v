using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Em que aba o jogador está. O jogo avisa a troca só nas abas que têm uma
    /// lista. Nas outras, conta as setas, e o próximo aviso do jogo conserta a conta.
    /// </summary>
    internal sealed class AbasDoMenuDePausa
    {
        private sealed class Aba
        {
            public string Nome;
            public int Tela;
            public bool JogoAvisa;
        }

        private static readonly Aba[] Abas =
        {
            new Aba { Nome = "Mapa", Tela = TelasDoMenu.AbaMapa },   // só avisa ao abrir o menu, e não na volta
            new Aba { Nome = "Resumo", Tela = TelasDoMenu.AbaResumo, JogoAvisa = true },
            new Aba { Nome = "Estatísticas", Tela = TelasDoMenu.AbaEstatisticas },
            new Aba { Nome = "Configurações", Tela = TelasDoMenu.AbaConfiguracoes, JogoAvisa = true },
            new Aba { Nome = "Jogo", Tela = TelasDoMenu.AbaJogo, JogoAvisa = true },
            new Aba { Nome = "Online", Tela = 42 },
            new Aba { Nome = "Amigos", Tela = 2 },
            new Aba { Nome = "Galeria", Tela = 3 },
            new Aba { Nome = "Loja", Tela = 18 },
            new Aba { Nome = "Rockstar Editor", Tela = 147 },
        };

        /// <summary>O aviso do jogo leva meio segundo. Sem ele até aqui, o jogo não pegou a tecla.</summary>
        private const int EsperaDoAvisoMs = 700;

        /// <summary>Sem aviso pra esperar, só junta os toques rápidos, pra falar a aba onde o jogador parou.</summary>
        private const int EsperaDosToquesMs = 150;

        private const int NenhumaAba = -1;

        private int _atual;
        private int _avisada = NenhumaAba;
        private int _esperada;
        private int _mexeuEm;
        private bool _esperando;

        public string Atual => Texto.De("{0}, aba", Texto.De(Abas[_atual].Nome));

        public int TelaAtual => Abas[_atual].Tela;

        public static bool EhAba(int tela) => Array.Exists(Abas, aba => aba.Tela == tela);

        public void Reiniciar()
        {
            _atual = _esperada = 0;
            _avisada = NenhumaAba;
            _esperando = false;
        }

        public void Mexer(int direcao, int agora)
        {
            _esperada = Numeros.AndarEmCirculo(_esperada, direcao, Abas.Length);
            _mexeuEm = agora;
            _esperando = true;
        }

        /// <summary>O jogo disse em que aba está.</summary>
        public void Confirmar(int tela)
        {
            int indice = Array.FindIndex(Abas, aba => aba.Tela == tela);
            if (indice < 0)
                return;

            _atual = _avisada = indice;

            // Com toques rápidos, o aviso de uma aba chega com o jogador já indo pra outra.
            if (_esperando && indice != _esperada)
                return;

            _esperada = indice;
            _esperando = false;
        }

        /// <summary>True quando a aba mudou e o jogo não avisou.</summary>
        public bool MudouSemAviso(int agora)
        {
            bool vemAviso = VemAviso();
            if (!_esperando || agora - _mexeuEm < (vemAviso ? EsperaDoAvisoMs : EsperaDosToquesMs))
                return false;

            _esperando = false;
            if (vemAviso)
            {
                // Era pra ter vindo um aviso: o jogo não pegou a tecla.
                _esperada = _atual;
                return false;
            }

            bool mudou = _esperada != _atual;
            _atual = _esperada;
            return mudou;
        }

        /// <summary>
        /// O aviso do jogo só muda quando a aba avisada muda. Ir do Resumo pras Estatísticas,
        /// que não avisam, e voltar pro Resumo repete o mesmo aviso, e nada chega.
        /// </summary>
        private bool VemAviso() => Abas[_esperada].JogoAvisa && _esperada != _avisada;
    }
}

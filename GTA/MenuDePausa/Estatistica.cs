using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Um número das estatísticas do jogo. Os nomes e as unidades vieram de
    /// github.com/nikankad/GtaVEditor (StatNames.txt, licença Apache-2.0).
    /// </summary>
    internal sealed class Estatistica
    {
        private const int MsPorMinuto = 60000;
        private const int MinutosPorHora = 60;

        /// <summary>O terceiro parâmetro dos natives de estatística, sempre este nos scripts do jogo.</summary>
        private const int ParametroFixo = -1;

        private readonly string _nome;
        private readonly string _chave;
        private readonly bool _doPersonagem;
        private readonly Func<int, string> _ler;

        private Estatistica(string nome, string chave, Func<int, string> ler, bool doPersonagem = true)
        {
            _nome = nome;
            _chave = chave;
            _ler = ler;
            _doPersonagem = doPersonagem;
        }

        public static Estatistica Quantidade(string nome, string chave) =>
            new Estatistica(nome, chave, hash => ComSeparador(Inteiro(hash)));

        public static Estatistica Dolares(string nome, string chave) => new Estatistica(nome, chave, hash =>
        {
            string valor = ComSeparador(Inteiro(hash));
            return valor == null ? null : Texto.De("{0} dólares", valor);
        });

        /// <summary>Uma habilidade, que o jogo conta de 0 a 100.</summary>
        public static Estatistica Habilidade(string nome, string chave) => new Estatistica(nome, chave, hash =>
        {
            int? valor = Inteiro(hash);
            return valor >= 0 && valor <= 100 ? valor + "%" : null;
        });

        /// <summary>O jogo guarda em milésimos de segundo.</summary>
        public static Estatistica Tempo(string nome, string chave) =>
            new Estatistica(nome, chave, hash => EmHoras(Inteiro(hash)));

        /// <summary>O jogo guarda em metros.</summary>
        public static Estatistica Distancia(string nome, string chave) => new Estatistica(nome, chave, hash =>
        {
            float? metros = Decimal(hash);
            return metros >= 0f ? TextoDeDistancia.MetrosOuQuilometros(metros.Value) : null;
        });

        /// <summary>Uma porcentagem do jogo todo, igual pros três personagens.</summary>
        public static Estatistica PorcentagemGeral(string nome, string chave) => new Estatistica(nome, chave, hash =>
        {
            float? valor = Decimal(hash);
            return valor >= 0f && valor <= 100f ? valor.Value.ToString("0.#", Idioma.Cultura) + "%" : null;
        }, doPersonagem: false);

        /// <summary>"Mortes: 3", ou null se o jogo não respondeu.</summary>
        public string Descrever(int personagem)
        {
            string valor = _ler(HashPara(personagem));
            return valor == null ? null : Texto.De(_nome) + ": " + valor;
        }

        /// <summary>O número puro, pra comparar, ou null.</summary>
        public int? Numero(int personagem) => Inteiro(HashPara(personagem));

        private int HashPara(int personagem) =>
            Game.GenerateHash(_doPersonagem ? "SP" + personagem + "_" + _chave : _chave);

        private static int? Inteiro(int hash)
        {
            using (var saida = new OutputArgument())
            {
                return Function.Call<bool>(Hash.STAT_GET_INT, hash, saida, ParametroFixo)
                    ? saida.GetResult<int>()
                    : (int?)null;
            }
        }

        private static float? Decimal(int hash)
        {
            using (var saida = new OutputArgument())
            {
                return Function.Call<bool>(Hash.STAT_GET_FLOAT, hash, saida, ParametroFixo)
                    ? saida.GetResult<float>()
                    : (float?)null;
            }
        }

        private static string ComSeparador(int? valor) => valor >= 0 ? valor.Value.ToString("N0", Idioma.Cultura) : null;

        private static string EmHoras(int? ms)
        {
            // Um tempo que não coube no número vem negativo.
            if (ms == null || ms < 0)
                return null;

            int minutos = ms.Value / MsPorMinuto;
            return minutos < MinutosPorHora
                ? Texto.De("{0} min", minutos)
                : Texto.De("{0} h e {1} min", minutos / MinutosPorHora, minutos % MinutosPorHora);
        }
    }
}

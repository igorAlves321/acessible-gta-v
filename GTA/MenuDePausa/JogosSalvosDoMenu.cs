using System;
using System.Collections.Generic;
using System.IO;

namespace GtaAcessivel
{
    /// <summary>
    /// Carregar jogo e Enviar jogo salvo. O mod sabe quais jogos existem, pelos
    /// arquivos, mas o jogo não diz qual deles está em cada linha: dizer um nome
    /// errado aqui faria o jogador carregar o jogo errado.
    /// </summary>
    internal sealed class JogosSalvosDoMenu : ConteudoDoMenu
    {
        private readonly ColunaDoMenu _coluna = new ColunaDoMenu();
        private int _item;

        // O único jogo salvo já descrito, ou null se há mais de um e não dá pra saber qual é qual.
        private string _unico;

        public override string AoFocar()
        {
            _unico = null;
            List<JogoSalvo> salvos;
            try
            {
                salvos = JogosSalvos.Listar();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Só o tipo: a mensagem do erro traz a pasta, com o nome do usuário.
                Log.Erro("Menu de pausa: não deu pra ler os jogos salvos. " + ex.GetType().Name + ".");
                return Texto.De("Não consegui ler os jogos salvos.");
            }

            if (salvos.Count == 0)
                return Texto.De("Nenhum jogo salvo.");

            if (salvos.Count == 1)
                _unico = Descrever(salvos[0]);

            string quantos = salvos.Count == 1 ? Texto.De("1 jogo salvo.") : Texto.De("{0} jogos salvos.", salvos.Count);
            return quantos + " " + Texto.De("O mais novo: {0}.", Descrever(salvos[0]));
        }

        public override string AoEntrar(int agora) => AoIrPraLinha(TelasDoMenu.Nenhuma, agora);

        public override string AoIrPraLinha(int item, int agora)
        {
            _item = item;
            _coluna.Pedir(ColunaDoMenu.DoMeio, agora);
            return null;
        }

        public override string Atualizar(int agora)
        {
            if (!_coluna.Esperando)
                return null;

            int? linha = _coluna.Ler(agora);
            if (_coluna.Esperando)
                return null;

            Log.Info("Jogos salvos: item=" + _item + " linha=" + (linha?.ToString() ?? "sem resposta") + ".");
            if (_unico != null)
                return _unico;

            // A linha zero é o título com a quantidade, então a linha 1 é o jogo salvo 1.
            return linha > 0
                ? Texto.De("Jogo salvo {0}. O nome eu não consigo ler.", linha)
                : Texto.De("Jogo salvo. Qual é, eu não consigo ler.");
        }

        private static string Descrever(JogoSalvo salvo)
        {
            string nome = salvo.Nome.Length == 0 ? Texto.De("sem nome") : salvo.Nome;
            string quando = salvo.Quando.ToString("g", Idioma.Cultura);
            return salvo.Automatico
                ? Texto.De("{0}, salvo sozinho em {1}", nome, quando)
                : Texto.De("{0}, salvo em {1}", nome, quando);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Simulador
{
    /// <summary>
    /// O log legível de cada missão: o que o jogo mostrou, o que o mod falou, o que
    /// o jogador simulado fez e pensou, e o resumo de cada etapa. Os tons e sons
    /// saem agrupados, pra não afogar as falas.
    /// </summary>
    public sealed class Diario
    {
        private readonly StringBuilder _texto = new StringBuilder();
        private int _tonsJuntos;
        private int _tonsDesde;
        private readonly SortedDictionary<string, int> _sonsJuntos = new SortedDictionary<string, int>();
        private float _ladoDosTons;

        public int Falas { get; private set; }
        public int FalasCortadas { get; private set; }

        public void Titulo(string titulo, string simplificacoes)
        {
            _texto.AppendLine($"# {titulo}").AppendLine();
            if (!string.IsNullOrEmpty(simplificacoes))
                _texto.AppendLine("**O que o roteiro de mentira simplifica:** " + simplificacoes).AppendLine();
            _texto.AppendLine("Legenda: **MOD** é o que o leitor de tela falou, *(cortada)* quer dizer que outra fala interrompeu antes do fim; **JOGADOR** é o que o jogador simulado fez; **TELA** é o que o jogo mostrou (o jogador simulado não vê isso); **JOGO** é o que aconteceu no mundo.").AppendLine();
        }

        public void Etapa(string nome)
        {
            DescarregarTons();
            _texto.AppendLine().AppendLine($"### {nome}").AppendLine();
        }

        public void Tela(string s) => Linha("TELA", s);
        public void Jogo(string s) => Linha("JOGO", s);
        public void Jogador(string s) => Linha("JOGADOR", s);

        public void Mod(Ouvida o)
        {
            if (o.EhTom)
            {
                if (_tonsJuntos == 0) _tonsDesde = o.Quando;
                _tonsJuntos++;
                _ladoDosTons += o.Lado;
                if (o.Quando - _tonsDesde > 5000) DescarregarTons();
                return;
            }

            if (o.Som != null)
            {
                _sonsJuntos.TryGetValue(o.Som, out int n);
                _sonsJuntos[o.Som] = n + 1;
                return;
            }

            DescarregarTons();
            Falas++;
            Linha("MOD", o.Texto);
        }

        /// <summary>Marca as falas cortadas depois que tudo rodou (o corte só se sabe depois).</summary>
        public void MarcarCortadas(IEnumerable<Ouvida> tudo)
        {
            foreach (Ouvida o in tudo.Where(x => x.Cortada && x.Texto != null))
            {
                FalasCortadas++;
                string marca = Hora(o.Quando) + " **MOD** " + o.Texto;
                int i = _texto.ToString().IndexOf(marca, StringComparison.Ordinal);
                if (i >= 0) _texto.Insert(i + marca.Length, " *(cortada)*");
            }
        }

        public void FimDaEtapa(ResultadoDaEtapa r)
        {
            DescarregarTons();
            string fim = r.Fim == Simulador.FimDaEtapa.Cumprida ? "cumprida" : "TRAVOU";
            string falhas = r.Falhas == 0 ? "" : $", {r.Falhas} falha(s): {string.Join("; ", r.Motivos)}";
            _texto.AppendLine().AppendLine($"> **Etapa {fim}** em {r.DuracaoMs / 1000.0:0.0} s{falhas}{(r.Observacao != null ? " (" + r.Observacao + ")" : "")}.");
        }

        public void Texto(string s) => _texto.AppendLine(s);

        private void DescarregarTons()
        {
            if (_tonsJuntos > 0)
            {
                string lado = _ladoDosTons / _tonsJuntos < -0.3f ? ", mais à esquerda" : _ladoDosTons / _tonsJuntos > 0.3f ? ", mais à direita" : "";
                Linha("SOM", $"{_tonsJuntos} bipe(s) do mod{lado}", _tonsDesde);
                _tonsJuntos = 0;
                _ladoDosTons = 0;
            }

            if (_sonsJuntos.Count > 0)
            {
                Linha("SOM", "sons do mod: " + string.Join(", ", _sonsJuntos.Select(kv => kv.Value > 1 ? $"{kv.Key} ({kv.Value}x)" : kv.Key)));
                _sonsJuntos.Clear();
            }
        }

        private void Linha(string quem, string s, int? quando = null)
        {
            if (quem != "SOM") DescarregarTons();
            _texto.AppendLine($"{Hora(quando ?? Tempo.Agora)} **{quem}** {s}  ");
        }

        private static string Hora(int ms) => $"`{ms / 60000:00}:{ms / 1000 % 60:00}.{ms / 100 % 10}`";

        public void Salvar(string arquivo)
        {
            DescarregarTons();
            Directory.CreateDirectory(Path.GetDirectoryName(arquivo));
            File.WriteAllText(arquivo, _texto.ToString());
        }
    }
}

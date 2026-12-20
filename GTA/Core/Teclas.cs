using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace GtaAcessivel
{
    /// <summary>
    /// Converte as teclas da configuração ("Ctrl+NumPad0") em Keys
    /// e diz qual ação uma tecla apertada dispara.
    /// </summary>
    public class Teclas
    {
        private readonly Dictionary<Keys, string> _acaoPorTecla = new Dictionary<Keys, string>();
        private readonly Dictionary<string, Keys> _teclaPorAcao = new Dictionary<string, Keys>();
        private readonly List<string> _recusadas = new List<string>();

        /// <summary>As ações cuja tecla na configuração não é uma tecla válida. Elas ficam sem tecla.</summary>
        public IReadOnlyList<string> Recusadas => _recusadas;

        public Teclas(Configuracao config)
        {
            foreach (var par in config.Teclas)
            {
                if (!TentarLer(par.Value, out Keys tecla))
                {
                    Log.Erro($"Tecla inválida para {par.Key}: \"{par.Value}\".");
                    _recusadas.Add(par.Key);
                    continue;
                }

                _teclaPorAcao[par.Key] = tecla;

                if (_acaoPorTecla.TryGetValue(tecla, out string jaUsada))
                    Log.Erro($"A tecla {par.Value} está em {jaUsada} e em {par.Key}. Ficou só em {jaUsada}.");
                else
                    _acaoPorTecla[tecla] = par.Key;
            }
        }

        /// <summary>Nome da ação da tecla, ou null se a tecla não faz nada no mod.</summary>
        public string AcaoDe(KeyEventArgs e)
        {
            return _acaoPorTecla.TryGetValue(e.KeyData, out string acao) ? acao : null;
        }

        /// <summary>Tecla configurada pra uma ação, ou Keys.None se ela não tem tecla válida.</summary>
        public Keys TeclaDe(string acao)
        {
            return _teclaPorAcao.TryGetValue(acao, out Keys tecla) ? tecla : Keys.None;
        }

        public static bool TentarLer(string texto, out Keys tecla)
        {
            tecla = Keys.None;
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            foreach (string parte in texto.Split('+'))
            {
                string nome = parte.Trim();
                switch (nome.ToLowerInvariant())
                {
                    case "ctrl":
                    case "control":
                        tecla |= Keys.Control;
                        continue;
                    case "shift":
                        tecla |= Keys.Shift;
                        continue;
                    case "alt":
                        tecla |= Keys.Alt;
                        continue;
                }

                if (!NomeDeTecla(nome, out Keys parteTecla))
                    return false;

                tecla |= parteTecla;
            }

            return (tecla & Keys.KeyCode) != Keys.None;
        }

        /// <summary>
        /// Só aceita o nome de uma tecla ("NumPad5", "F2"). O Enum.TryParse também
        /// aceita número ("5") e lista ("A, B") e devolve uma tecla que ninguém escreveu.
        /// </summary>
        private static bool NomeDeTecla(string nome, out Keys tecla)
        {
            tecla = Keys.None;
            if (nome.Length == 0 || nome.Contains(",") || SoDigitos(nome))
                return false;

            return Enum.TryParse(nome, true, out tecla) && Enum.IsDefined(typeof(Keys), tecla);
        }

        private static bool SoDigitos(string texto)
        {
            foreach (char letra in texto)
            {
                if (!char.IsDigit(letra))
                    return false;
            }

            return true;
        }
    }
}

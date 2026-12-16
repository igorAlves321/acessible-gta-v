using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace GtaAcessivel.Nucleo
{
    /// <summary>
    /// Converte as teclas do config.json ("Shift+F9") em Keys
    /// e diz qual ação uma tecla apertada dispara.
    /// </summary>
    public class Teclas
    {
        private readonly Dictionary<Keys, string> _acaoPorTecla = new Dictionary<Keys, string>();

        public Teclas(Configuracao config)
        {
            foreach (var par in config.Teclas)
            {
                if (TentarLer(par.Value, out Keys tecla))
                {
                    if (_acaoPorTecla.ContainsKey(tecla))
                        Log.Erro($"A tecla {par.Value} está em duas ações. Ficou só em {_acaoPorTecla[tecla]}.");
                    else
                        _acaoPorTecla[tecla] = par.Key;
                }
                else
                {
                    Log.Erro($"Tecla inválida para {par.Key}: \"{par.Value}\".");
                }
            }
        }

        /// <summary>Retorna o nome da ação da tecla, ou null se a tecla não faz nada.</summary>
        public string AcaoDe(KeyEventArgs e)
        {
            return _acaoPorTecla.TryGetValue(e.KeyData, out string acao) ? acao : null;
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

                if (!Enum.TryParse(nome, true, out Keys parteTecla))
                    return false;

                tecla |= parteTecla;
            }

            return (tecla & Keys.KeyCode) != Keys.None;
        }
    }
}

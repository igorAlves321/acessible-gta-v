using System;
using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>Itens que o jogador pediu pra acompanhar, e o último texto falado de cada um.</summary>
    public sealed class Acompanhamento
    {
        private readonly Dictionary<ItemDeMenu, string> _ultimoTexto = new Dictionary<ItemDeMenu, string>();

        /// <summary>Começa ou para de acompanhar. Devolve true se começou.</summary>
        public bool Alternar(ItemDeMenu item)
        {
            if (_ultimoTexto.Remove(item))
                return false;

            _ultimoTexto[item] = item.Descrever();
            return true;
        }

        /// <summary>Textos que mudaram desde a última vez. Item que dá erro sai da lista e é avisado.</summary>
        public List<string> Novidades()
        {
            var novidades = new List<string>();
            foreach (ItemDeMenu item in new List<ItemDeMenu>(_ultimoTexto.Keys))
            {
                try
                {
                    string texto = item.Descrever();
                    if (texto == _ultimoTexto[item])
                        continue;

                    _ultimoTexto[item] = texto;
                    novidades.Add(texto);
                }
                catch (Exception ex)
                {
                    _ultimoTexto.Remove(item);
                    Log.Erro("Erro ao acompanhar " + item.Nome + ".", ex);
                    novidades.Add("Erro ao ler " + item.Nome + ". Parei de acompanhar");
                }
            }

            return novidades;
        }
    }
}

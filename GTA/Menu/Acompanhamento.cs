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

        /// <summary>Relê tudo calado. Serve pra troca de idioma, que muda o texto sem mudar o valor.</summary>
        public void Reler()
        {
            foreach (ItemDeMenu item in new List<ItemDeMenu>(_ultimoTexto.Keys))
            {
                try
                {
                    _ultimoTexto[item] = item.Descrever();
                }
                catch (Exception ex)
                {
                    // Quem avisa e tira da lista é Novidades(), que vai dar o mesmo erro.
                    Log.Erro("Erro ao reler " + item.Nome + ".", ex);
                }
            }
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
                    novidades.Add(Texto.De("Erro ao ler {0}. Parei de acompanhar", item.Nome));
                }
            }

            return novidades;
        }
    }
}

using System.Collections.Generic;
using System.Linq;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu "Comer, beber e fumar": um item por grupo do cardápio, que abre a lista
    /// dele, e os medidores. Coisa nova no cardápio entra sozinha aqui.
    /// </summary>
    public sealed class MenuDeConsumo
    {
        private readonly Consumo _consumo;
        private readonly List<TipoDeConsumo> _grupos = Cardapio.Grupos.ToList();
        private readonly List<ItemDeMenu> _itensDoTopo = new List<ItemDeMenu>();
        private int _grupoAberto;

        public MenuDeConsumo(Consumo consumo)
        {
            _consumo = consumo;

            // Os grupos vêm primeiro, na ordem de _grupos, pra voltar pro que estava aberto.
            for (int i = 0; i < _grupos.Count; i++)
            {
                int indice = i;
                TipoDeConsumo tipo = _grupos[i];
                _itensDoTopo.Add(ItemDeMenu.Comando(Cardapio.NomeDoGrupo(tipo), () => Abrir(indice),
                    () => QuantosItens(Cardapio.DoGrupo(tipo).Count)));
            }

            _itensDoTopo.Add(new ItemDeMenu("Embriaguez", consumo.Alcool.Descrever));
            _itensDoTopo.Add(new ItemDeMenu("Efeito da cannabis", consumo.Cannabis.Descrever));
            _itensDoTopo.Add(ItemDeMenu.Comando("Cortar os efeitos", consumo.CortarEfeitos));

            Menu = new MenuFalado("Comer, beber e fumar", _itensDoTopo.ToArray());
        }

        public MenuFalado Menu { get; }

        private void Abrir(int indice)
        {
            _grupoAberto = indice;
            TipoDeConsumo tipo = _grupos[indice];
            List<ItemDeMenu> itens = Cardapio.DoGrupo(tipo).ConvertAll(
                coisa => ItemDeMenu.Comando(coisa.Nome, () => _consumo.Consumir(coisa), () => DescreverEfeito(coisa)));
            itens.Add(ItemDeMenu.Comando("Voltar aos grupos", VoltarAosGrupos));

            Menu.TrocarItens(itens);
            Fala.Pedir(Texto.De(Cardapio.NomeDoGrupo(tipo)) + ". " + Menu.DescreverItemAtual());
        }

        private void VoltarAosGrupos()
        {
            Menu.TrocarItens(_itensDoTopo, _grupoAberto);
            Fala.Pedir(Texto.De("Grupos.") + " " + Menu.DescreverItemAtual());
        }

        private static string QuantosItens(int quantos) =>
            quantos == 1 ? Texto.De("1 item") : Texto.De("{0} itens", quantos);

        private static string DescreverEfeito(Consumivel coisa)
        {
            if (coisa.AlcoolMs > 0)
                return Texto.De("álcool");
            if (coisa.CannabisMs > 0)
                return Texto.De("cannabis");
            return coisa.SemEfeito ? Texto.De("sem efeito no jogo") : Texto.De("recupera vida");
        }
    }
}

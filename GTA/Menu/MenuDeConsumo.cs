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
        private readonly List<TipoDeConsumo> _tipos = Cardapio.Grupos.ToList();
        private readonly MenuDeGrupos _grupos;

        public MenuDeConsumo(Consumo consumo)
        {
            _consumo = consumo;

            // Os grupos vêm primeiro, na ordem de _tipos, pra voltar pro que estava aberto.
            var itensDoTopo = new List<ItemDeMenu>();
            for (int i = 0; i < _tipos.Count; i++)
            {
                int indice = i;
                TipoDeConsumo tipo = _tipos[i];
                itensDoTopo.Add(ItemDeMenu.Comando(Cardapio.NomeDoGrupo(tipo), () => Abrir(indice),
                    () => QuantosItens(Cardapio.DoGrupo(tipo).Count)));
            }

            itensDoTopo.Add(new ItemDeMenu("Embriaguez", consumo.Alcool.Descrever));
            itensDoTopo.Add(new ItemDeMenu("Efeito da cannabis", consumo.Cannabis.Descrever));
            itensDoTopo.Add(ItemDeMenu.Comando("Cortar os efeitos", consumo.CortarEfeitos));

            _grupos = new MenuDeGrupos("Comer, beber e fumar", itensDoTopo, "Voltar aos grupos", "Grupos.");
        }

        public MenuFalado Menu => _grupos.Menu;

        private void Abrir(int indice)
        {
            TipoDeConsumo tipo = _tipos[indice];
            List<ItemDeMenu> itens = Cardapio.DoGrupo(tipo).ConvertAll(
                coisa => ItemDeMenu.Comando(coisa.Nome, () => _consumo.Consumir(coisa), () => DescreverEfeito(coisa)));
            _grupos.Mostrar(indice, itens, Texto.De(Cardapio.NomeDoGrupo(tipo)));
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

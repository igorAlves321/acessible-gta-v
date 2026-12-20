using System;

namespace GtaAcessivel
{
    /// <summary>Liga e desliga cada aviso dos arredores. A escolha fica salva.</summary>
    public static class MenuDosArredores
    {
        private static ConfiguracaoDosArredores Opcoes => Configuracao.Atual.Arredores;

        public static MenuFalado Criar() => new MenuFalado("Avisos a pé",
            Opcao("Queda", () => Opcoes.AvisarQueda, valor => Opcoes.AvisarQueda = valor),
            Opcao("Água", () => Opcoes.AvisarAgua, valor => Opcoes.AvisarAgua = valor),
            Opcao("Veículo vindo", () => Opcoes.AvisarVeiculoVindo, valor => Opcoes.AvisarVeiculoVindo = valor),
            Opcao("Trânsito dirigindo", () => Opcoes.AvisarTransito, valor => Opcoes.AvisarTransito = valor),
            Opcao("Lugar fechado", () => Opcoes.AvisarLugarFechado, valor => Opcoes.AvisarLugarFechado = valor),
            Opcao("Escada de mão", () => Opcoes.AvisarEscadaDeMao, valor => Opcoes.AvisarEscadaDeMao = valor),
            Opcao("Portas", () => Opcoes.AvisarPortas, valor => Opcoes.AvisarPortas = valor),
            Opcao("Itens", () => Opcoes.AvisarItens, valor => Opcoes.AvisarItens = valor),
            Opcao("Bipe até o item", () => Opcoes.GuiarAteItem, valor => Opcoes.GuiarAteItem = valor),
            Opcao("Lugares úteis", () => Opcoes.AvisarLugaresUteis, valor => Opcoes.AvisarLugaresUteis = valor),
            Opcao("Ladeira", () => Opcoes.AvisarLadeira, valor => Opcoes.AvisarLadeira = valor),
            Opcao("Profundidade", () => Opcoes.AvisarProfundidade, valor => Opcoes.AvisarProfundidade = valor),
            Opcao("Dano do veículo", () => Opcoes.AvisarDanoDoVeiculo, valor => Opcoes.AvisarDanoDoVeiculo = valor),
            Opcao("Polícia por perto", () => Opcoes.AvisarPolicia, valor => Opcoes.AvisarPolicia = valor));

        private static ItemDeMenu Opcao(string nome, Func<bool> ler, Action<bool> mudar)
        {
            return ItemDeMenu.Opcao(nome, ler, ligado =>
            {
                mudar(ligado);
                Configuracao.Atual.Salvar();
            });
        }
    }
}

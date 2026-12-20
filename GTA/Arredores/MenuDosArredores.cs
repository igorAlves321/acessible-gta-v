namespace GtaAcessivel
{
    /// <summary>Liga e desliga cada aviso dos arredores. A escolha fica salva.</summary>
    public static class MenuDosArredores
    {
        private static ConfiguracaoDosArredores Opcoes => Configuracao.Atual.Arredores;

        public static MenuFalado Criar() => new MenuFalado("Avisos a pé",
            OpcaoSalva.Criar("Queda", () => Opcoes.AvisarQueda, valor => Opcoes.AvisarQueda = valor),
            OpcaoSalva.Criar("Água", () => Opcoes.AvisarAgua, valor => Opcoes.AvisarAgua = valor),
            OpcaoSalva.Criar("Veículo vindo", () => Opcoes.AvisarVeiculoVindo, valor => Opcoes.AvisarVeiculoVindo = valor),
            OpcaoSalva.Criar("Trânsito dirigindo", () => Opcoes.AvisarTransito, valor => Opcoes.AvisarTransito = valor),
            OpcaoSalva.Criar("Lugar fechado", () => Opcoes.AvisarLugarFechado, valor => Opcoes.AvisarLugarFechado = valor),
            OpcaoSalva.Criar("Escada de mão", () => Opcoes.AvisarEscadaDeMao, valor => Opcoes.AvisarEscadaDeMao = valor),
            OpcaoSalva.Criar("Portas", () => Opcoes.AvisarPortas, valor => Opcoes.AvisarPortas = valor),
            OpcaoSalva.Criar("Itens", () => Opcoes.AvisarItens, valor => Opcoes.AvisarItens = valor),
            OpcaoSalva.Criar("Bipe até o item", () => Opcoes.GuiarAteItem, valor => Opcoes.GuiarAteItem = valor),
            OpcaoSalva.Criar("Lugares úteis", () => Opcoes.AvisarLugaresUteis, valor => Opcoes.AvisarLugaresUteis = valor),
            OpcaoSalva.Criar("Ladeira", () => Opcoes.AvisarLadeira, valor => Opcoes.AvisarLadeira = valor),
            OpcaoSalva.Criar("Profundidade", () => Opcoes.AvisarProfundidade, valor => Opcoes.AvisarProfundidade = valor),
            OpcaoSalva.Criar("Dano do veículo", () => Opcoes.AvisarDanoDoVeiculo, valor => Opcoes.AvisarDanoDoVeiculo = valor),
            OpcaoSalva.Criar("Polícia por perto", () => Opcoes.AvisarPolicia, valor => Opcoes.AvisarPolicia = valor));
    }
}

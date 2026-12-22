using System;

namespace GtaAcessivel
{
    /// <summary>
    /// As opções que deixam o jogo fácil demais, juntas e longe das outras. Todas vêm
    /// desligadas, e nada no mod liga uma delas sozinho.
    /// </summary>
    internal static class MenuDasApelativas
    {
        /// <param name="aplicarAjudas">Põe a mudança no jogo na hora.</param>
        public static MenuFalado Criar(Action aplicarAjudas)
        {
            ItemDeMenu Ajuda(string nome, Func<ConfiguracaoDoCombate, bool> ler, Action<ConfiguracaoDoCombate, bool> mudar) =>
                OpcaoSalva.Criar(nome, () => ler(Configuracao.Atual.Combate), ligado =>
                {
                    mudar(Configuracao.Atual.Combate, ligado);
                    aplicarAjudas();
                });

            return new MenuFalado("Opções apelativas",
                Ajuda("Munição infinita", c => c.MunicaoInfinita, (c, ligado) => c.MunicaoInfinita = ligado),
                ItemDeMenu.Opcao("Veículo indestrutível", () => Configuracao.Atual.Veiculo.VeiculoIndestrutivel,
                    ligado => ConfiguracaoDosVeiculos.Gravar(o => o.VeiculoIndestrutivel = ligado), LembreteDoIndestrutivel),
                Ajuda("Jogador invencível", c => c.JogadorInvencivel, (c, ligado) => c.JogadorInvencivel = ligado),
                Ajuda("Polícia ignora você", c => c.PoliciaIgnora, (c, ligado) => c.PoliciaIgnora = ligado));
        }

        private static string LembreteDoIndestrutivel() => Configuracao.Atual.Veiculo.VeiculoIndestrutivel
            ? Texto.De("Vale pro veículo em que você estiver. Fica em pausa em missões e cenas.")
            : "";
    }
}

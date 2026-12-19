using System;

namespace GtaAcessivel
{
    /// <summary>Menu dos seguranças: a equipe, as ordens, o mordomo e as opções.</summary>
    internal static class MenuDosSegurancas
    {
        private static readonly int[] VelocidadesKmh = { 40, 60, 80, 100, 120 };

        private static ConfiguracaoDosSegurancas Opcoes => Configuracao.Atual.Segurancas;

        public static MenuFalado Criar(CentralDeSegurancas central) => new MenuFalado("Seguranças",
            ItemDeMenu.Comando("Chamar segurança", central.Chamar, central.LerQuantos),
            new ItemDeMenu("Equipe", central.LerEquipe),
            ItemDeMenu.Comando("Me sigam", central.MandarSeguir),
            ItemDeMenu.Comando("Fiquem aqui", central.MandarFicar),
            ItemDeMenu.Comando("Trazer todos pra perto", central.TrazerPraPerto),
            ItemDeMenu.Comando("Curar todos", central.Curar),
            Opcao("Defender", () => Opcoes.Defender, valor =>
            {
                Opcoes.Defender = valor;
                central.AplicarDefesa();
            }),
            new ItemDeMenu("Mordomo", central.LerServico),
            ItemDeMenu.Comando("Mordomo, traga meu último veículo", central.TrazerUltimoVeiculo),
            ItemDeMenu.Comando("Mordomo, traga um carro novo", central.TrazerCarroNovo),
            ItemDeMenu.Comando("Buzinar o veículo do mordomo", central.Buzinar, central.LerVeiculo),
            ItemDeMenu.Comando("Mordomo, dirija até o waypoint", central.LevarAoWaypoint),
            ItemDeMenu.Comando("Velocidade do mordomo", () => TrocarVelocidade(central), LerVelocidade),
            ItemDeMenu.Comando("Parar o serviço do mordomo", central.PararServico),
            ItemDeMenu.Comando("Mandar um embora", central.MandarUmEmbora),
            ItemDeMenu.Comando("Mandar todos embora", central.MandarTodosEmbora),
            Opcao("Avisar quem fica pra trás", () => Opcoes.AvisarDistancia, valor => Opcoes.AvisarDistancia = valor),
            Opcao("Voltar sozinhos", () => Opcoes.VoltarSozinhos, valor => Opcoes.VoltarSozinhos = valor),
            Opcao("Ficar em missões", () => Opcoes.FicarEmMissoes, valor => Opcoes.FicarEmMissoes = valor));

        private static string LerVelocidade() => Texto.De("{0} quilômetros por hora", Opcoes.VelocidadeDoMordomoKmh);

        /// <summary>Passa pra próxima da lista e, depois da última, volta pra primeira.</summary>
        private static void TrocarVelocidade(CentralDeSegurancas central)
        {
            int seguinte = Array.FindIndex(VelocidadesKmh, v => v > Opcoes.VelocidadeDoMordomoKmh);
            Opcoes.VelocidadeDoMordomoKmh = VelocidadesKmh[Math.Max(0, seguinte)];
            Configuracao.Atual.Salvar();
            central.AplicarVelocidade();
            Fala.Pedir(Texto.De("Velocidade do mordomo") + ": " + LerVelocidade() + ".");
        }

        private static ItemDeMenu Opcao(string nome, Func<bool> ler, Action<bool> mudar)
        {
            string Estado() => ler() ? Texto.De("ligado") : Texto.De("desligado");

            return ItemDeMenu.Comando(nome, () =>
            {
                mudar(!ler());
                Configuracao.Atual.Salvar();
                Fala.Pedir(Texto.De(nome) + ": " + Estado() + ".");
            }, Estado);
        }
    }
}

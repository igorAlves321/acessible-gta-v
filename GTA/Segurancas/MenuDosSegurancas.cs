using System;

namespace GtaAcessivel
{
    /// <summary>Menu dos seguranças: a equipe, as ordens, o mordomo e as opções.</summary>
    internal static class MenuDosSegurancas
    {
        private static readonly int[] VelocidadesKmh = { 40, 60, 80, 100, 120 };
        private static readonly int[] Coletes = { 0, 50, 100 };

        private static ConfiguracaoDosSegurancas Opcoes => Configuracao.Atual.Segurancas;

        public static MenuFalado Criar(CentralDeSegurancas central) => new MenuFalado("Seguranças",
            ItemDeMenu.Comando("Chamar segurança", central.Chamar, central.LerQuantos),
            new ItemDeMenu("Equipe", central.LerEquipe),
            ItemDeMenu.Comando("Me sigam", central.MandarSeguir),
            ItemDeMenu.Comando("Fiquem aqui", central.MandarFicar),
            ItemDeMenu.Comando("Vão até o waypoint", central.MandarAoWaypoint),
            ItemDeMenu.Comando("Ataquem o alvo", central.AtacarOAlvo),
            ItemDeMenu.Comando("Cessar fogo", central.CessarFogo),
            ItemDeMenu.Comando("Trazer todos pra perto", central.TrazerPraPerto),
            ItemDeMenu.Comando("Curar todos", central.Curar),
            Opcao("Defender", () => Opcoes.Defender, valor =>
            {
                Opcoes.Defender = valor;
                central.AplicarDefesa();
            }),
            ItemDeMenu.Escolha("Estilo de combate", () => Opcoes.Estilo, valor =>
            {
                Opcoes.Estilo = valor;
                Configuracao.Atual.Salvar();
                central.AplicarEstilo();
            }, EstilosDeCombate.Nome, () => EstilosDeCombate.Explicar(Opcoes.Estilo)),
            Opcao("Seguranças invencíveis", () => Opcoes.Invenciveis, valor =>
            {
                Opcoes.Invenciveis = valor;
                central.AplicarInvencibilidade();
            }),
            ItemDeMenu.Comando("Limite de seguranças", TrocarLimite, () => Opcoes.LimiteValido.ToString()),
            Escolha("Roupa dos seguranças", () => Opcoes.Modelo, valor => Opcoes.Modelo = valor,
                EquipamentoDosSegurancas.Nome, "Vale pra quem você chamar daqui pra frente."),
            Escolha("Arma dos seguranças", () => Opcoes.Arma, valor =>
            {
                Opcoes.Arma = valor;
                central.AplicarArma();
            }, EquipamentoDosSegurancas.Nome),
            Escolha("Formação", () => Opcoes.Formacao, valor =>
            {
                Opcoes.Formacao = valor;
                central.AplicarFormacao();
            }, EquipamentoDosSegurancas.Nome),
            ItemDeMenu.Comando("Colete dos seguranças", TrocarColete, LerColete),
            new ItemDeMenu("Mordomo", central.LerServico),
            ItemDeMenu.Comando("Mordomo, traga meu último veículo", central.TrazerUltimoVeiculo),
            ItemDeMenu.Comando("Mordomo, traga um carro novo", central.TrazerCarroNovo),
            ItemDeMenu.Comando("Buzinar o veículo do mordomo", central.Buzinar, central.LerVeiculo),
            Opcao("Bipe do mordomo", () => Opcoes.BipeDoMordomo, valor =>
            {
                Opcoes.BipeDoMordomo = valor;
                if (valor)
                    Tons.TentarDeNovo();
            }),
            ItemDeMenu.Comando("Mordomo, dirija até o waypoint", central.LevarAoWaypoint),
            ItemDeMenu.Comando("Mordomo, venha me buscar de carro", central.ResgatarDeCarro),
            ItemDeMenu.Comando("Mordomo, venha me buscar de helicóptero", central.ResgatarDeHelicoptero),
            ItemDeMenu.Comando("Mordomo, venha me buscar de barco", central.ResgatarDeBarco),
            ItemDeMenu.Comando("Velocidade do mordomo", () => TrocarVelocidade(central), LerVelocidade),
            ItemDeMenu.Comando("Parar o serviço do mordomo", central.PararServico),
            ItemDeMenu.Comando("Mandar um embora", central.MandarUmEmbora),
            ItemDeMenu.Comando("Mandar todos embora", central.MandarTodosEmbora),
            Opcao("Avisar pessoa armada", () => Opcoes.AvisarArmados, valor => Opcoes.AvisarArmados = valor),
            Opcao("Avisar vida dos seguranças", () => Opcoes.AvisarVida, valor => Opcoes.AvisarVida = valor),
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

        private static void TrocarLimite()
        {
            Opcoes.Limite = Numeros.AndarEmCirculo(Opcoes.LimiteValido - 1, 1, Opcoes.LimiteMaximoAgora) + 1;
            Configuracao.Atual.Salvar();
            string texto = Texto.De("Limite de seguranças") + ": " + Opcoes.LimiteValido + ".";
            if (Opcoes.FicarEmMissoes && Opcoes.LimiteValido == Opcoes.LimiteMaximoAgora)
                texto += " " + Texto.De("Com Ficar em missões ligado, o máximo é {0}, pra sobrar lugar pra quem a missão trouxer.",
                    Opcoes.LimiteMaximoAgora);
            Fala.Pedir(texto);
        }

        private static string LerColete() => Opcoes.ColeteValido == 0
            ? Texto.De("sem colete")
            : Numeros.Porcentagem(Opcoes.ColeteValido, 100);

        private static void TrocarColete()
        {
            int seguinte = Array.FindIndex(Coletes, c => c > Opcoes.ColeteValido);
            Opcoes.Colete = Coletes[Math.Max(0, seguinte)];
            Configuracao.Atual.Salvar();
            Fala.Pedir(Texto.De("Colete dos seguranças") + ": " + LerColete() + ". "
                + Texto.De("Vale pra quem chegar e ao curar."));
        }

        /// <summary>Opção de lista: cada escolha passa pro valor seguinte e, depois do último, volta pro primeiro.</summary>
        /// <param name="lembrete">Em português, dito depois do valor novo. É traduzido na hora de falar.</param>
        private static ItemDeMenu Escolha<T>(string nome, Func<T> ler, Action<T> mudar, Func<T, string> falar,
            string lembrete = null) where T : struct, Enum
        {
            return ItemDeMenu.Escolha(nome, ler, valor =>
            {
                mudar(valor);
                Configuracao.Atual.Salvar();
            }, falar, lembrete == null ? (Func<string>)null : () => Texto.De(lembrete));
        }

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

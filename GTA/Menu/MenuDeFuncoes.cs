using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Ajudas rápidas: consertar, desvirar, levar pra rua, rádio, indestrutível, curar, polícia, waypoint e explodir veículos.</summary>
    public static class MenuDeFuncoes
    {
        // Acima disso do chão, em metros, o veículo está voando ou afundando, não capotado.
        private const float AlturaMaximaParaDesvirar = 5f;

        // Solta um pouco acima do chão, em metros, pra nenhuma roda nascer enterrada.
        private const float FolgaAoDesvirar = 0.5f;

        // Parte vertical do "pra cima" do veículo: 1 é de pé, 0 é de lado, -1 é de cabeça pra baixo.
        private const float InclinacaoDePe = 0.7f;

        /// <param name="veiculoDaEquipe">Diz se o veículo é dos seguranças ou do mordomo, que nunca explodem.</param>
        /// <param name="ehSeguranca">Diz se a pessoa é segurança ou o mordomo, que nenhuma explosão pode pegar.</param>
        /// <param name="procuradoMudou">Chamado depois de mudar as estrelas, pra o aviso de procurado não repetir a fala.</param>
        /// <param name="levarPraRua">O mesmo comando da tecla, que confere o piloto automático.</param>
        public static MenuFalado Criar(Func<Vehicle, bool> veiculoDaEquipe, Func<Ped, bool> ehSeguranca,
            Action procuradoMudou, Action levarPraRua) => new MenuFalado("Funções",
            ItemDeMenu.Comando("Reparar veículo", () => NoVeiculo(Reparar)),
            ItemDeMenu.Comando("Desvirar veículo", () => NoVeiculo(Desvirar)),
            ItemDeMenu.Comando("Levar o carro pra rua", levarPraRua),
            ItemDeMenu.Opcao("Rádio sempre desligado", () => Configuracao.Atual.Veiculo.RadioSempreDesligado,
                ligado => ConfiguracaoDosVeiculos.Gravar(o => o.RadioSempreDesligado = ligado)),
            ItemDeMenu.Opcao("Veículo indestrutível", () => Configuracao.Atual.Veiculo.VeiculoIndestrutivel,
                ligado => ConfiguracaoDosVeiculos.Gravar(o => o.VeiculoIndestrutivel = ligado), LembreteDoIndestrutivel),
            ItemDeMenu.Comando("Encher vida e colete", () => SePuder(EncherVidaEColete)),
            ItemDeMenu.Comando("Subir nível de procurado", () => SePuder(() => MudarProcurado(1, procuradoMudou)), LerProcurado),
            ItemDeMenu.Comando("Baixar nível de procurado", () => SePuder(() => MudarProcurado(-1, procuradoMudou)), LerProcurado),
            ItemDeMenu.Comando("Marcar waypoint aqui", () => SePuder(MarcarWaypointAqui)),
            ItemDeMenu.Comando("Explodir veículos por perto", () => ExplodirVeiculos(veiculoDaEquipe, ehSeguranca)));

        private static string LembreteDoIndestrutivel() => Configuracao.Atual.Veiculo.VeiculoIndestrutivel
            ? Texto.De("Vale pro veículo em que você estiver. Fica em pausa em missões e cenas.")
            : "";

        private static void SePuder(Action acao)
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo == null)
                acao();
            else
                Fala.Pedir(motivo);
        }

        private static void NoVeiculo(Action<Vehicle> acao)
        {
            SePuder(() =>
            {
                Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
                if (veiculo == null)
                    Fala.Pedir(Texto.De("Você está a pé. Entre num veículo primeiro."));
                else if (veiculo.IsDead)
                    Fala.Pedir(Texto.De("O veículo está destruído, não tem conserto."));
                else
                    acao(veiculo);
            });
        }

        private static void Reparar(Vehicle veiculo)
        {
            veiculo.Repair();

            // Garante motor e tanque cheios, que são o que faz o veículo pegar fogo.
            veiculo.EngineHealth = Veiculos.SaudeCheia;
            veiculo.PetrolTankHealth = Veiculos.SaudeCheia;
            Fala.Pedir(Texto.De("{0} reparado.", Veiculos.Nome(veiculo)));
        }

        private static void Desvirar(Vehicle veiculo)
        {
            if (EstaDePe(veiculo))
            {
                Fala.Pedir(Texto.De("O veículo não está virado."));
                return;
            }

            if (veiculo.HeightAboveGround > AlturaMaximaParaDesvirar)
            {
                Fala.Pedir(Texto.De("O veículo está longe do chão. Não dá pra desvirar agora."));
                return;
            }

            veiculo.Rotation = new Vector3(0f, 0f, veiculo.Heading);
            veiculo.Velocity = Vector3.Zero;
            veiculo.PositionNoOffset = veiculo.Position + new Vector3(0f, 0f, FolgaAoDesvirar);
            veiculo.PlaceOnGround();
            Fala.Pedir(EstaDePe(veiculo) ? Texto.De("Veículo desvirado.") : Texto.De("Não deu pra desvirar o veículo aqui."));
        }

        private static bool EstaDePe(Vehicle veiculo) => veiculo.UpVector.Z > InclinacaoDePe;

        private static void EncherVidaEColete()
        {
            Ped eu = Game.Player.Character;
            eu.Health = eu.MaxHealth;
            eu.Armor = Game.Player.MaxArmor;
            Fala.Pedir(Texto.De("Vida e colete cheios."));
        }

        private static string LerProcurado() => MenuDoJogador.Estrelas(Game.Player.WantedLevel);

        private static void MudarProcurado(int passo, Action procuradoMudou)
        {
            if (passo > 0 && Configuracao.Atual.Combate.PoliciaIgnora)
            {
                Fala.Pedir(Texto.De("A polícia ignora você. Desligue isso no menu Combate pra subir o procurado."));
                return;
            }

            int atual = Game.Player.WantedLevel;
            int novo = atual + passo;
            if (novo < 0)
            {
                Fala.Pedir(Texto.De("Você já está sem estrelas."));
                return;
            }

            // Em algumas missões o jogo limita ou desliga a polícia.
            if (novo > Game.MaxWantedLevel)
            {
                Fala.Pedir(Texto.De("O jogo não deixa passar de {0} agora.", MenuDoJogador.Estrelas(atual)));
                return;
            }

            Game.Player.WantedLevel = novo;
            procuradoMudou();
            Fala.Pedir(Texto.De("Procurado: {0}.", MenuDoJogador.Estrelas(novo)));
        }

        private static void ExplodirVeiculos(Func<Vehicle, bool> veiculoDaEquipe, Func<Ped, bool> ehSeguranca)
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgirForaDeMissao();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            ExplosaoDeVeiculos.Resultado resultado = ExplosaoDeVeiculos.Explodir(Game.Player.Character, veiculoDaEquipe, ehSeguranca);
            Log.Info("Explodir veículos: " + resultado.Explodidos + " explodidos, "
                + resultado.PertoDemais + " perto demais.");
            Fala.Pedir(DescreverExplosao(resultado));
        }

        private static string DescreverExplosao(ExplosaoDeVeiculos.Resultado resultado)
        {
            int explodidos = resultado.Explodidos;
            int deFora = resultado.PertoDemais;
            if (explodidos == 0 && deFora == 0)
                return Texto.De("Nenhum veículo pra explodir a até {0}.", TextoDeDistancia.Metros(ExplosaoDeVeiculos.Raio));

            // Nada explodiu: uma frase só, com o motivo.
            if (explodidos == 0)
                return deFora == 1
                    ? Texto.De("Nenhum explodido: 1 está perto demais de você ou dos seus.")
                    : Texto.De("Nenhum explodido: {0} estão perto demais de você ou dos seus.", deFora);

            string frase = explodidos == 1
                ? Texto.De("1 veículo explodido.")
                : Texto.De("{0} veículos explodidos.", explodidos);
            if (deFora == 0)
                return frase;

            return frase + " " + (deFora == 1
                ? Texto.De("1 ficou de fora, perto demais de você ou dos seus.")
                : Texto.De("{0} ficaram de fora, perto demais de você ou dos seus.", deFora));
        }

        private static void MarcarWaypointAqui()
        {
            Vector3 aqui = Game.Player.Character.Position;
            World.WaypointPosition = aqui;
            Fala.Pedir(Texto.De("Waypoint marcado aqui. {0}.", ModPrincipal.DescreverLugar(aqui)));
        }
    }
}

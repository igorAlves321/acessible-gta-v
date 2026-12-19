using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Ajudas rápidas: consertar, desvirar, curar, polícia e waypoint.</summary>
    public static class MenuDeFuncoes
    {
        // Motor e tanque vão até 1000 no jogo.
        private const float SaudeCheia = 1000f;

        // Acima disso do chão, em metros, o veículo está voando ou afundando, não capotado.
        private const float AlturaMaximaParaDesvirar = 5f;

        // Solta um pouco acima do chão, em metros, pra nenhuma roda nascer enterrada.
        private const float FolgaAoDesvirar = 0.5f;

        // Parte vertical do "pra cima" do veículo: 1 é de pé, 0 é de lado, -1 é de cabeça pra baixo.
        private const float InclinacaoDePe = 0.7f;

        public static MenuFalado Criar() => new MenuFalado("Funções",
            ItemDeMenu.Comando("Reparar veículo", () => NoVeiculo(Reparar)),
            ItemDeMenu.Comando("Desvirar veículo", () => NoVeiculo(Desvirar)),
            ItemDeMenu.Comando("Encher vida e colete", () => SePuder(EncherVidaEColete)),
            ItemDeMenu.Comando("Subir nível de procurado", () => SePuder(() => MudarProcurado(1)), LerProcurado),
            ItemDeMenu.Comando("Baixar nível de procurado", () => SePuder(() => MudarProcurado(-1)), LerProcurado),
            ItemDeMenu.Comando("Marcar waypoint aqui", () => SePuder(MarcarWaypointAqui)));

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
                    Fala.Pedir("Você está a pé. Entre num veículo primeiro.");
                else if (veiculo.IsDead)
                    Fala.Pedir("O veículo está destruído, não tem conserto.");
                else
                    acao(veiculo);
            });
        }

        private static void Reparar(Vehicle veiculo)
        {
            veiculo.Repair();

            // Garante motor e tanque cheios, que são o que faz o veículo pegar fogo.
            veiculo.EngineHealth = SaudeCheia;
            veiculo.PetrolTankHealth = SaudeCheia;
            Fala.Pedir(Veiculos.Nome(veiculo) + " reparado.");
        }

        private static void Desvirar(Vehicle veiculo)
        {
            if (EstaDePe(veiculo))
            {
                Fala.Pedir("O veículo não está virado.");
                return;
            }

            if (veiculo.HeightAboveGround > AlturaMaximaParaDesvirar)
            {
                Fala.Pedir("O veículo está longe do chão. Não dá pra desvirar agora.");
                return;
            }

            veiculo.Rotation = new Vector3(0f, 0f, veiculo.Heading);
            veiculo.Velocity = Vector3.Zero;
            veiculo.PositionNoOffset = veiculo.Position + new Vector3(0f, 0f, FolgaAoDesvirar);
            veiculo.PlaceOnGround();
            Fala.Pedir(EstaDePe(veiculo) ? "Veículo desvirado." : "Não deu pra desvirar o veículo aqui.");
        }

        private static bool EstaDePe(Vehicle veiculo) => veiculo.UpVector.Z > InclinacaoDePe;

        private static void EncherVidaEColete()
        {
            Ped eu = Game.Player.Character;
            eu.Health = eu.MaxHealth;
            eu.Armor = Game.Player.MaxArmor;
            Fala.Pedir("Vida e colete cheios.");
        }

        private static string LerProcurado() => MenuDoJogador.Estrelas(Game.Player.WantedLevel);

        private static void MudarProcurado(int passo)
        {
            int atual = Game.Player.WantedLevel;
            int novo = atual + passo;
            if (novo < 0)
            {
                Fala.Pedir("Você já está sem estrelas.");
                return;
            }

            // Em algumas missões o jogo limita ou desliga a polícia.
            if (novo > Game.MaxWantedLevel)
            {
                Fala.Pedir("O jogo não deixa passar de " + MenuDoJogador.Estrelas(atual) + " agora.");
                return;
            }

            Game.Player.WantedLevel = novo;
            Fala.Pedir("Procurado: " + MenuDoJogador.Estrelas(novo) + ".");
        }

        private static void MarcarWaypointAqui()
        {
            Vector3 aqui = Game.Player.Character.Position;
            World.WaypointPosition = aqui;
            Fala.Pedir("Waypoint marcado aqui. " + ModPrincipal.DescreverLugar(aqui) + ".");
        }
    }
}

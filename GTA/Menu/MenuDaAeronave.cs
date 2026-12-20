using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Os instrumentos de voo, pra pilotar sem ver o painel: altitude, altura do
    /// chão, velocidade, subida, rumo, nariz, inclinação, trem de pouso, motor,
    /// rotores e o destino. Fora de avião ou helicóptero, todo item diz isso.
    /// </summary>
    public static class MenuDaAeronave
    {
        private const double GrausPorRadiano = 180.0 / Math.PI;

        // Menos que isso é ruído do voo: falar "subindo 0" ou "1 grau" só confunde.
        private const float SubidaQueImporta = 0.5f;       // m/s
        private const int ArfagemQueImporta = 2;           // graus
        private const int InclinacaoQueImporta = 3;        // graus

        /// <param name="destino">O destino que o bipe segue, ou null sem destino.</param>
        public static MenuFalado Criar(Func<Vector3?> destino) => new MenuFalado("Aeronave",
            Item("Altitude", v => MenuDaNavegacao.AcimaDoMar(v.Position.Z)),
            Item("Altura do chão", v => TextoDeDistancia.Metros(Math.Max(0f, v.HeightAboveGround))),
            Item("Velocidade", v => TextoDeVelocidade.Kmh(v.Speed)),
            Item("Subida", v => Subida(v.Velocity.Z)),
            Item("Rumo", MenuDaNavegacao.RumoDe),
            Item("Nariz", Nariz),
            Item("Inclinação lateral", InclinacaoLateral),
            Item("Trem de pouso", MenuDoVeiculo.TremDePouso),
            Item("Motor", MenuDoVeiculo.Motor),
            Item("Rotores", Rotores),
            ItemComDestino("Destino", destino, DestinoComRumo),
            ItemComDestino("Tempo até o destino", destino, (v, alvo) => MenuDaNavegacao.TempoAteODestino(alvo)));

        private static ItemDeMenu Item(string nome, Func<Vehicle, string> ler)
        {
            return new ItemDeMenu(nome, () =>
            {
                Vehicle aeronave = AeronaveAtual();
                return aeronave == null ? Texto.De("fora de avião ou helicóptero") : ler(aeronave);
            });
        }

        private static ItemDeMenu ItemComDestino(string nome, Func<Vector3?> destino, Func<Vehicle, Vector3, string> ler)
        {
            return Item(nome, aeronave =>
            {
                Vector3? alvo = destino();
                return alvo.HasValue ? ler(aeronave, alvo.Value) : Texto.De("nenhum destino marcado");
            });
        }

        private static Vehicle AeronaveAtual()
        {
            Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
            return veiculo != null && veiculo.IsAircraft ? veiculo : null;
        }

        /// <summary>"subindo 4 metros por segundo", "descendo 12 metros por segundo" ou "nivelado".</summary>
        private static string Subida(float metrosPorSegundo)
        {
            if (Math.Abs(metrosPorSegundo) < SubidaQueImporta)
                return Texto.De("nivelado");

            string quanto = TextoDeDistancia.Metros(Math.Abs(metrosPorSegundo));
            return metrosPorSegundo > 0f
                ? Texto.De("subindo {0} por segundo", quanto)
                : Texto.De("descendo {0} por segundo", quanto);
        }

        /// <summary>Quanto o nariz aponta acima ou abaixo do horizonte.</summary>
        private static string Nariz(Vehicle aeronave)
        {
            int graus = GrausAcimaDoHorizonte(aeronave.ForwardVector);
            if (Math.Abs(graus) < ArfagemQueImporta)
                return Texto.De("nivelado");
            return graus > 0
                ? Texto.De("{0} graus pra cima", graus)
                : Texto.De("{0} graus pra baixo", -graus);
        }

        /// <summary>
        /// Pra que lado a aeronave está deitada. Se o lado direito aponta pro chão,
        /// ela está inclinada pra direita. Conta pelos vetores, e não pelo ângulo do
        /// jogo, pra não depender do sinal que ele usa.
        /// </summary>
        private static string InclinacaoLateral(Vehicle aeronave)
        {
            if (aeronave.UpVector.Z < 0f)
                return Texto.De("de cabeça pra baixo");

            int praDireita = -GrausAcimaDoHorizonte(aeronave.RightVector);
            if (Math.Abs(praDireita) < InclinacaoQueImporta)
                return Texto.De("nivelado");
            return praDireita > 0
                ? Texto.De("{0} graus pra direita", praDireita)
                : Texto.De("{0} graus pra esquerda", -praDireita);
        }

        /// <summary>Ângulo de uma direção da aeronave com o horizonte. Positivo = acima.</summary>
        private static int GrausAcimaDoHorizonte(Vector3 direcao)
        {
            float z = Numeros.Limitar(direcao.Z, -1f, 1f);
            return (int)Math.Round(Math.Asin(z) * GrausPorRadiano);
        }

        private static string Rotores(Vehicle aeronave)
        {
            if (aeronave.ClassType != VehicleClass.Helicopters)
                return Texto.De("só helicóptero tem");

            return Texto.De("principal {0}, cauda {1}",
                Numeros.Porcentagem(aeronave.HeliMainRotorHealth, Veiculos.SaudeCheia),
                Numeros.Porcentagem(aeronave.HeliTailRotorHealth, Veiculos.SaudeCheia));
        }

        /// <summary>"2,4 quilômetros a nordeste, à direita, rumo 45 graus": o rumo é pra comparar com o da aeronave.</summary>
        private static string DestinoComRumo(Vehicle aeronave, Vector3 destino)
        {
            int rumo = Bussola.GrausDaDirecao(destino - aeronave.Position);
            return Texto.De("{0}, rumo {1} graus", ModPrincipal.DescreverRumo(destino), rumo);
        }
    }
}

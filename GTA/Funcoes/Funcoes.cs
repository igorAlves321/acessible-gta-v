using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Liga o teleporte, a criação de veículos e as opções do veículo ao ciclo do
    /// mod. Os menus ficam em GTA/Menu/, e o trabalho em Teleporte.cs,
    /// CriadorDeVeiculos.cs, CarroPraRua.cs, RadioDesligado.cs e VeiculoIndestrutivel.cs.
    /// </summary>
    public partial class ModPrincipal
    {
        // Estáticos porque a lista _menus é montada antes do construtor.
        private static readonly Teleporte TeleporteDoJogador = new Teleporte();
        private static readonly CriadorDeVeiculos Criador = new CriadorDeVeiculos();
        private const int IntervaloDoIndestrutivelMs = 250;

        private static readonly RadioDesligado Radio = new RadioDesligado();
        private static readonly VeiculoIndestrutivel Indestrutivel = new VeiculoIndestrutivel();
        private static readonly Intervalo VigiaDoIndestrutivel = new Intervalo(IntervaloDoIndestrutivelMs);
        private static readonly MenuDeCriarVeiculo CriarVeiculo = new MenuDeCriarVeiculo(Criador,
            modelo => Segurancas.TrazerModelo(modelo.Modelo, modelo.Nome));

        private void TickFuncoes()
        {
            Proteger("no teleporte", TickTeleporte, TeleporteDoJogador.Desistir);
            Proteger("ao listar os modelos", CriarVeiculo.Tick, CriarVeiculo.Cancelar);
            Proteger("ao criar o veículo", Criador.Tick, Criador.Encerrar);
            Proteger("ao desligar o rádio", () => Radio.Atualizar(_config.Veiculo.RadioSempreDesligado),
                () => _config.Veiculo.RadioSempreDesligado = false);
            if (VigiaDoIndestrutivel.Passou(Game.GameTime))
                Proteger("no veículo indestrutível", () => Indestrutivel.Atualizar(_config.Veiculo.VeiculoIndestrutivel),
                    LargarIndestrutivel);
        }

        /// <summary>Erro desliga a opção só até recarregar, e devolve o veículo ao normal.</summary>
        private void LargarIndestrutivel()
        {
            _config.Veiculo.VeiculoIndestrutivel = false;
            Limpeza.Tentar("o veículo indestrutível", Indestrutivel.Soltar);
        }

        private void TickTeleporte()
        {
            // O piloto dirigiria pro destino antigo a partir do lugar novo.
            if (TeleporteDoJogador.EmAndamento && _pilotoLigado)
                DesligarPiloto(new FimDoPiloto(Texto.De("Piloto automático desligado."), PrioridadeDaFala.Informativa), false);

            bool estavaIndo = TeleporteDoJogador.EmAndamento;
            TeleporteDoJogador.Tick();
            if (estavaIndo && !TeleporteDoJogador.EmAndamento)
                PararDeSeguirSeChegou();
        }

        /// <summary>Ctrl+NumPad 4 ou o menu Funções: põe o veículo atual na rua mais perto.</summary>
        private void LevarCarroPraRua()
        {
            Ped eu = Game.Player.Character;
            // O piloto primeiro: com ele ligado, "Pare o veículo primeiro" mandaria o jogador brigar com ele.
            string motivo = _pilotoLigado
                ? Texto.De("Desligue o piloto automático primeiro.")
                : CarroPraRua.MotivoPraNaoLevar(eu);
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            // O encostar e a faixa do modo Completo seguiriam a rua de onde o carro saiu.
            CancelarEncostar("");
            ZerarAssistente();
            CarroPraRua.Tentar(Veiculos.AtualDe(eu), out string fala);
            Fala.Pedir(fala);
        }

        /// <summary>Erro larga a tarefa, então é avisado uma vez só e o próximo pedido começa limpo.</summary>
        private static void Proteger(string onde, Action tarefa, Action largar)
        {
            try
            {
                tarefa();
            }
            catch (Exception ex)
            {
                Log.Erro("Erro " + onde + ".", ex);
                Fala.Pedir(Texto.De("Erro {0}.", Texto.De(onde)), PrioridadeDaFala.Critica);
                largar();
            }
        }

        /// <summary>Uma função que falha ao encerrar não impede as outras.</summary>
        private static void EncerrarFuncoes()
        {
            Limpeza.Tentar("o teleporte", TeleporteDoJogador.Encerrar);
            Limpeza.Tentar("o veículo criado", Criador.Encerrar);
            Limpeza.Tentar("a proteção do veículo indestrutível", Indestrutivel.Soltar);
        }
    }
}

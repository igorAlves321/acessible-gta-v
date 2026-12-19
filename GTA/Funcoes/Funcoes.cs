using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Liga o teleporte e a criação de veículos ao ciclo do mod. Os menus ficam em
    /// GTA/Menu/, e o trabalho em Teleporte.cs e CriadorDeVeiculos.cs.
    /// </summary>
    public partial class ModPrincipal
    {
        // Estáticos porque a lista _menus é montada antes do construtor.
        private static readonly Teleporte TeleporteDoJogador = new Teleporte();
        private static readonly CriadorDeVeiculos Criador = new CriadorDeVeiculos();
        private static readonly MenuDeCriarVeiculo CriarVeiculo = new MenuDeCriarVeiculo(Criador);

        private void TickFuncoes()
        {
            Proteger("no teleporte", TickTeleporte, TeleporteDoJogador.Desistir);
            Proteger("ao listar os modelos", CriarVeiculo.Tick, CriarVeiculo.Cancelar);
            Proteger("ao criar o veículo", Criador.Tick, Criador.Encerrar);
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

        private static void EncerrarFuncoes()
        {
            try
            {
                TeleporteDoJogador.Encerrar();
                Criador.Encerrar();
            }
            catch (Exception ex)
            {
                Log.Erro("Erro ao encerrar as funções.", ex);
            }
        }
    }
}

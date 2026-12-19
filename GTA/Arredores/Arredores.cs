using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Perigos e coisas úteis pra quem anda a pé. Este arquivo tem só o ciclo;
    /// cada aviso está no seu arquivo, e aviso novo é uma linha em CriarAvisos.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly HashSet<string> _avisosComErro = new HashSet<string>();
        private Dictionary<string, Action> _avisosDosArredores;

        private Dictionary<string, Action> CriarAvisos() => new Dictionary<string, Action>
        {
            ["queda e água"] = TickAvisoDeChao,
            ["veículo vindo"] = TickVeiculoVindo,
            ["lugar fechado e escada de mão"] = TickAvisoDeLugar,
            ["portas e itens"] = TickPortasEItens,
            ["fôlego"] = TickDiarioDeFolego,
        };

        /// <summary>Chamado a cada tick pelo ModPrincipal.</summary>
        private void TickArredores()
        {
            if (!PodeUsarRadarAgora() || MenuDePausaAberto || Game.Player.Character.IsInVehicle())
            {
                PararAvisoDeChao();
                return;
            }

            if (_avisosDosArredores == null)
                _avisosDosArredores = CriarAvisos();

            foreach (KeyValuePair<string, Action> aviso in _avisosDosArredores)
                RodarAviso(aviso.Key, aviso.Value);
        }

        /// <summary>O erro de um aviso não derruba os outros, e é falado e logado uma vez só.</summary>
        private void RodarAviso(string nome, Action rodar)
        {
            try
            {
                rodar();
            }
            catch (Exception ex)
            {
                if (!_avisosComErro.Add(nome))
                    return;

                Log.Erro("Erro no aviso de " + nome + ".", ex);
                Fala.Pedir("Erro no aviso de " + nome + ". Veja o log.", PrioridadeDaFala.Critica);
            }
        }
    }
}

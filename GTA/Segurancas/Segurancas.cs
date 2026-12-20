using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Liga os seguranças e o mordomo ao ciclo do mod. Quem decide é a
    /// CentralDeSegurancas; as outras classes desta pasta fazem uma coisa cada.
    /// </summary>
    public partial class ModPrincipal
    {
        private static readonly Ped[] NenhumInimigo = new Ped[0];

        private readonly BipeDoMordomo _bipeDoMordomo = new BipeDoMordomo();

        // Estática porque QuemEPessoa, que é estático, pergunta o nome a ela.
        private static readonly CentralDeSegurancas Segurancas =
            new CentralDeSegurancas(LerWaypoint, PessoaNaMira, QuemEPessoa);

        private void TickSegurancas()
        {
            if (Game.IsPaused || Game.IsLoading)
                return;

            Proteger("nos seguranças",
                () => Segurancas.Tick(InimigosDeAgora, SemPerigoConfirmado, MenuDePausaAberto), LargarSegurancasPorErro);
            Proteger("no bipe do mordomo", TickBipeDoMordomo, () => _config.Segurancas.BipeDoMordomo = false);
            Proteger("no aviso de pessoa armada", TickArmados, () => _config.Segurancas.AvisarArmados = false);
        }

        private void TickBipeDoMordomo()
        {
            if (!_config.Segurancas.BipeDoMordomo || MenuDePausaAberto)
                return;

            Ped mordomo = Segurancas.MordomoPraAchar;
            int agora = Game.GameTime;
            if (mordomo == null || agora - _ultimoBipe < IntervaloMinimoEntreBipes)
                return;

            // O radar e os inimigos esperam o fim deste bipe.
            if (_bipeDoMordomo.Tocar(Corpo.De(Game.Player.Character), mordomo.Position, agora))
                _ultimoBipe = agora + BipeDoMordomo.DuracaoMs;
        }

        private static void LargarSegurancasPorErro()
        {
            Segurancas.DispensarTudo();
            Fala.Pedir(Texto.De("Os seguranças foram embora."), PrioridadeDaFala.Critica);
        }

        private IReadOnlyList<Ped> InimigosDeAgora()
        {
            if (InimigosEmDia)
                return InimigosVivos();
            return NenhumInimigo;
        }

        /// <summary>Sem varredura recente, "nenhum inimigo" seria um chute.</summary>
        private bool SemPerigoConfirmado() => InimigosEmDia && InimigosVivos().Count == 0;

        private static void EncerrarSegurancas() => Segurancas.DispensarTudo();
    }
}

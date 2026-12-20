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

        // Estática porque QuemEPessoa, que é estático, pergunta o nome a ela.
        private static readonly CentralDeSegurancas Segurancas =
            new CentralDeSegurancas(LerWaypoint, PessoaNaMira, QuemEPessoa);

        private void TickSegurancas()
        {
            if (Game.IsPaused || Game.IsLoading)
                return;

            Proteger("nos seguranças",
                () => Segurancas.Tick(InimigosDeAgora, MenuDePausaAberto), LargarSegurancasPorErro);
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

        private static void EncerrarSegurancas() => Segurancas.DispensarTudo();
    }
}

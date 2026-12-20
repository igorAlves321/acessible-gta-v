using System;

namespace GtaAcessivel
{
    /// <summary>Menu do combate: quantos inimigos, onde está o mais próximo, e as opções.</summary>
    public static class MenuDoCombate
    {
        /// <param name="opcoes">Lida a cada uso, porque recarregar a configuração troca o objeto.</param>
        public static MenuFalado Criar(Func<string> inimigos, Func<string> maisProximo, Func<string> cobertura,
            Func<ConfiguracaoDoCombate> opcoes, Action salvar)
        {
            ItemDeMenu Opcao(string nome, Func<ConfiguracaoDoCombate, bool> ler, Action<ConfiguracaoDoCombate, bool> mudar)
            {
                string Estado() => ler(opcoes()) ? Texto.De("ligado") : Texto.De("desligado");

                return ItemDeMenu.Comando(nome, () =>
                {
                    mudar(opcoes(), !ler(opcoes()));
                    salvar();
                    Fala.Pedir(Texto.De(nome) + ": " + Estado() + ".");
                }, Estado);
            }

            return new MenuFalado("Combate",
                new ItemDeMenu("Inimigos", inimigos),
                new ItemDeMenu("Inimigo mais próximo", maisProximo),
                new ItemDeMenu("Cobertura mais próxima", cobertura),
                Opcao("Aviso de inimigos", c => c.AvisarInimigos, (c, ligado) => c.AvisarInimigos = ligado),
                Opcao("Bipe dos inimigos", c => c.BiparInimigos, (c, ligado) => c.BiparInimigos = ligado),
                Opcao("Falar quem está na mira", c => c.FalarNaMira, (c, ligado) => c.FalarNaMira = ligado),
                Opcao("Prender a mira no inimigo", c => c.PrenderMira, (c, ligado) => c.PrenderMira = ligado),
                Opcao("Trocar a parte do corpo mirada", c => c.TrocarParteDoCorpo, (c, ligado) => c.TrocarParteDoCorpo = ligado),
                Opcao("Aviso de cobertura", c => c.AvisarCobertura, (c, ligado) => c.AvisarCobertura = ligado),
                Opcao("Som de acerto", c => c.TonsDeAcerto, (c, ligado) => c.TonsDeAcerto = ligado),
                Opcao("Aviso de munição", c => c.AvisarMunicao, (c, ligado) => c.AvisarMunicao = ligado));
        }
    }

    public partial class ModPrincipal
    {
        // Sem varredura recente, "nenhum" seria um chute perigoso.
        private static string SemLeituraDeInimigos => Texto.De("sem leitura agora");

        private MenuFalado CriarMenuDoCombate() => MenuDoCombate.Criar(
            QuantosInimigos, InimigoMaisProximo, CoberturaMaisProxima, () => _config.Combate, () => _config.Salvar());

        private string QuantosInimigos()
        {
            if (!InimigosEmDia)
                return SemLeituraDeInimigos;

            int quantos = InimigosVivos().Count;
            return quantos == 0 ? Texto.De("nenhum") : quantos.ToString();
        }

        private string InimigoMaisProximo()
        {
            if (!InimigosEmDia)
                return SemLeituraDeInimigos;

            return InimigosVivos().Count == 0 ? Texto.De("nenhum") : DescreverPosicao(_inimigos[0]);
        }
    }
}

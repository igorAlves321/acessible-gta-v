using System;

namespace GtaAcessivel
{
    /// <summary>Menu do combate: quantos inimigos, onde está o mais próximo, e as opções.</summary>
    public static class MenuDoCombate
    {
        /// <param name="opcoes">Lida a cada uso, porque recarregar a configuração troca o objeto.</param>
        /// <param name="aplicarAjudas">Põe ou tira na hora as ajudas (munição infinita, invencível, polícia).</param>
        public static MenuFalado Criar(Func<string> inimigos, Func<string> maisProximo, Func<string> cobertura,
            Func<ConfiguracaoDoCombate> opcoes, Action salvar, Action aplicarAjudas)
        {
            ItemDeMenu Opcao(string nome, Func<ConfiguracaoDoCombate, bool> ler, Action<ConfiguracaoDoCombate, bool> mudar)
            {
                return ItemDeMenu.Opcao(nome, () => ler(opcoes()), ligado =>
                {
                    mudar(opcoes(), ligado);
                    salvar();
                });
            }

            ItemDeMenu Ajuda(string nome, Func<ConfiguracaoDoCombate, bool> ler, Action<ConfiguracaoDoCombate, bool> mudar)
            {
                return Opcao(nome, ler, (c, ligado) =>
                {
                    mudar(c, ligado);
                    aplicarAjudas();
                });
            }

            return new MenuFalado("Combate",
                new ItemDeMenu("Inimigos", inimigos),
                new ItemDeMenu("Inimigo mais próximo", maisProximo),
                new ItemDeMenu("Cobertura mais próxima", cobertura),
                Opcao("Aviso de inimigos", c => c.AvisarInimigos, (c, ligado) => c.AvisarInimigos = ligado),
                Opcao("Bipe dos inimigos", c => c.BiparInimigos, (c, ligado) => c.BiparInimigos = ligado),
                Opcao("Falar quem está na mira", c => c.FalarNaMira, (c, ligado) => c.FalarNaMira = ligado),
                Opcao("Prender a mira no inimigo", c => c.PrenderMira, (c, ligado) => c.PrenderMira = ligado),
                Opcao("Travar a mira no alvo da missão", c => c.TravarNoAlvoDaMissao, (c, ligado) => c.TravarNoAlvoDaMissao = ligado),
                Opcao("Não atirar em amigo na missão", c => c.NaoAtirarEmAmigo, (c, ligado) => c.NaoAtirarEmAmigo = ligado),
                Opcao("Se proteger sozinho na missão", c => c.ProtegerSozinho, (c, ligado) => c.ProtegerSozinho = ligado),
                Opcao("Mirar sozinho com o piloto", c => c.MirarNoPiloto, (c, ligado) => c.MirarNoPiloto = ligado),
                Opcao("Pegar a arma na mão sozinho", c => c.EmpunharArma, (c, ligado) => c.EmpunharArma = ligado),
                Opcao("Se proteger sozinho com o piloto", c => c.ProtegerNoPiloto, (c, ligado) => c.ProtegerNoPiloto = ligado),
                ItemDeMenu.Escolha("Alvo da mira presa", () => opcoes().AlvoDaMira, alvo =>
                {
                    opcoes().AlvoDaMira = alvo;
                    salvar();
                }, AlvosDaMira.Nome),
                Opcao("Prender a mira de dentro do veículo", c => c.PrenderMiraNoVeiculo, (c, ligado) => c.PrenderMiraNoVeiculo = ligado),
                Opcao("Trocar a parte do corpo mirada", c => c.TrocarParteDoCorpo, (c, ligado) => c.TrocarParteDoCorpo = ligado),
                Opcao("Aviso de cobertura", c => c.AvisarCobertura, (c, ligado) => c.AvisarCobertura = ligado),
                Opcao("Som de acerto", c => c.TonsDeAcerto, (c, ligado) => c.TonsDeAcerto = ligado),
                Opcao("Aviso de munição", c => c.AvisarMunicao, (c, ligado) => c.AvisarMunicao = ligado),
                Opcao("Tom da inclinação da mira", c => c.TomDaInclinacao, (c, ligado) => c.TomDaInclinacao = ligado),
                Ajuda("Munição infinita", c => c.MunicaoInfinita, (c, ligado) => c.MunicaoInfinita = ligado),
                Ajuda("Jogador invencível", c => c.JogadorInvencivel, (c, ligado) => c.JogadorInvencivel = ligado),
                Ajuda("Polícia ignora você", c => c.PoliciaIgnora, (c, ligado) => c.PoliciaIgnora = ligado));
        }
    }

    public partial class ModPrincipal
    {
        // Sem varredura recente, "nenhum" seria um chute perigoso.
        private static string SemLeituraDeInimigos => Texto.De("sem leitura agora");

        private MenuFalado CriarMenuDoCombate() => MenuDoCombate.Criar(
            QuantosInimigos, InimigoMaisProximo, CoberturaMaisProxima, () => _config.Combate, () => _config.Salvar(), AplicarAjudas);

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

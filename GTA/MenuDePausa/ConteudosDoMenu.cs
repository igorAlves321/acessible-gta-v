using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Qual conteúdo vale agora e se o jogador está dentro dele. Categoria nova com
    /// conteúdo é uma linha no construtor.
    /// </summary>
    internal sealed class ConteudosDoMenu
    {
        private const string PerdeOQueNaoSalvou = "Enter pede confirmação. O que não foi salvo se perde.";

        private readonly Dictionary<int, ConteudoDoMenu> _porCategoria;
        private ConteudoDoMenu _atual;

        public ConteudosDoMenu(HistoricoDeTextos historico)
        {
            _porCategoria = new Dictionary<int, ConteudoDoMenu>
            {
                [TelasDoMenu.Missao] = new MissaoDoResumo(historico),
                [TelasDoMenu.Ajuda] = new TextosDoResumo(historico.Ajudas, "Nenhuma ajuda guardada ainda."),
                [TelasDoMenu.Dialogos] = new TextosDoResumo(historico.Dialogos, "Nenhum diálogo guardado ainda."),
                [TelasDoMenu.NotificacoesDoResumo] =
                    new SoUmRecado("O texto das notificações eu não consigo ler: o jogo não passa pro mod."),
                [TelasDoMenu.RepetirMissao] = new MissoesPraRepetir(TipoDeMissao.Historia),
                [TelasDoMenu.RepetirEstranhos] = new MissoesPraRepetir(TipoDeMissao.Estranhos),
                [TelasDoMenu.CarregarJogo] = new JogosSalvosDoMenu(),
                [TelasDoMenu.EnviarJogoSalvo] = new JogosSalvosDoMenu(),
                [TelasDoMenu.NovoJogo] = new SoUmRecado(PerdeOQueNaoSalvou),
                [TelasDoMenu.SairDoJogo] = new SoUmRecado(PerdeOQueNaoSalvou),
            };
        }

        /// <summary>True se a categoria focada tem um conteúdo que não é de configurações.</summary>
        public bool Tem => _atual != null;

        /// <summary>True se o jogador entrou na lista da categoria.</summary>
        public bool Dentro { get; private set; }

        public void Esquecer()
        {
            _atual = null;
            Dentro = false;
        }

        /// <summary>O foco foi pra esta categoria. Devolve o nome dela e o conteúdo.</summary>
        /// <param name="nome">O nome da categoria como vai ser dito, já traduzido.</param>
        public string Focar(int categoria, string nome)
        {
            Dentro = false;
            _porCategoria.TryGetValue(categoria, out _atual);
            string conteudo = _atual?.AoFocar();
            return conteudo == null ? nome : nome + ". " + conteudo;
        }

        /// <summary>O jogador saiu da lista e voltou pra categoria.</summary>
        public void Sair() => Dentro = false;

        /// <summary>Só com Tem.</summary>
        public string Entrar(int agora)
        {
            Dentro = true;
            return _atual.AoEntrar(agora);
        }

        /// <summary>Só com Tem.</summary>
        public string IrPraLinha(int item, int agora)
        {
            Dentro = true;
            return _atual.AoIrPraLinha(item, agora);
        }

        public string Atualizar(int agora)
        {
            if (!Dentro || _atual == null)
                return null;

            int direcao = ControlesDoMenu.Vertical();
            return (direcao == 0 ? null : _atual.Andar(direcao)) ?? _atual.Atualizar(agora);
        }
    }
}

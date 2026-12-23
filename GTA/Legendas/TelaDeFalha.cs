namespace GtaAcessivel
{
    /// <summary>
    /// Lê a tela de falha de missão assim que ela aparece: o motivo ("Lamar morreu") e as
    /// opções, cada uma com a tecla dela. As opções só aparecem uns segundos depois, mas aí o
    /// jogo se pausa e os scripts param junto: esperar por elas é não falar nunca. As outras
    /// etapas continuam lidas, pra se em alguma situação o jogo não parar.
    /// </summary>
    public partial class ModPrincipal
    {
        // A tela troca de etapa só quando o jogador aperta algo: 100 ms responde na hora sem pesar o tick.
        private const int IntervaloDaTelaDeFalhaMs = 100;

        private readonly Intervalo _olharTelaDeFalha = new Intervalo(IntervaloDaTelaDeFalhaMs);
        private EtapaDaFalha _etapaDaFalha = EtapaDaFalha.Nenhuma;
        private bool _motivoDaFalhaDito;
        private string _opcoesDaFalhaDitas = "";
        private bool _avisouEstadoDaFalhaInvalido;

        /// <summary>True enquanto o jogo mostra a tela de falha. Aí o Esc é dela, e não abre o menu de pausa.</summary>
        private bool TelaDeFalhaNaTela => _etapaDaFalha != EtapaDaFalha.Nenhuma;

        private void TickTelaDeFalha()
        {
            if (!MemoriaDaFalha.VersaoConhecidaDoJogo || !_olharTelaDeFalha.Passou(Relogio.Agora))
                return;

            EtapaDaFalha etapa = LerEtapaDaFalha();
            if (etapa == _etapaDaFalha)
            {
                if (etapa == EtapaDaFalha.Aviso && LeATelaDeFalha)
                    FalarOpcoesQueMudaram();
                return;
            }

            EtapaDaFalha antes = _etapaDaFalha;
            _etapaDaFalha = etapa;
            Log.Info("Tela de falha: " + antes + " para " + etapa + " (estado " + MemoriaDaFalha.NumeroDoEstado
                + ", motivo " + (MemoriaDaFalha.Motivo.Length == 0 ? "nenhum" : MemoriaDaFalha.Motivo) + ").");

            if (etapa == EtapaDaFalha.Nenhuma)
            {
                _motivoDaFalhaDito = false;
                _opcoesDaFalhaDitas = "";
                return;
            }

            if (LeATelaDeFalha)
                FalarTelaDeFalha(etapa, antes);
        }

        private bool LeATelaDeFalha => Legendas.LerTelaDeFalha && !MenuDePausaAberto;

        /// <summary>Durante o aviso, o jogo ainda pode oferecer pular, e o jogador pode trocar o teclado pelo controle.</summary>
        private void FalarOpcoesQueMudaram()
        {
            string opcoes = TextoDaTelaDeFalha.Opcoes(EtapaDaFalha.Aviso);
            if (opcoes == _opcoesDaFalhaDitas)
                return;

            _opcoesDaFalhaDitas = opcoes;
            if (opcoes.Length > 0)
                Fala.Pedir(opcoes);
        }

        private EtapaDaFalha LerEtapaDaFalha()
        {
            EtapaDaFalha etapa = MemoriaDaFalha.Etapa;
            if (etapa != EtapaDaFalha.Nenhuma || MemoriaDaFalha.EstadoValido || _avisouEstadoDaFalhaInvalido)
                return etapa;

            // Um número fora da lista quer dizer lugar errado na memória: o resto da leitura também estaria.
            _avisouEstadoDaFalhaInvalido = true;
            Log.Erro("Tela de falha: estado " + MemoriaDaFalha.NumeroDoEstado + " fora da lista. A leitura da memória pode estar errada.");
            return etapa;
        }

        private void FalarTelaDeFalha(EtapaDaFalha etapa, EtapaDaFalha antes)
        {
            // O motivo vai uma vez por falha. Se o jogo pulou o aviso, ele vem junto das opções.
            bool comMotivo = !_motivoDaFalhaDito && etapa != EtapaDaFalha.Confirmar && etapa != EtapaDaFalha.ConfirmarPular;
            string opcoes = TextoDaTelaDeFalha.Opcoes(etapa);
            if (etapa == EtapaDaFalha.Aviso)
                _opcoesDaFalhaDitas = opcoes;
            else if (antes == EtapaDaFalha.Aviso && _opcoesDaFalhaDitas.Length > 0)
                return;

            string texto = comMotivo ? (TextoDaTelaDeFalha.Aviso() + " " + opcoes).Trim() : opcoes;
            _motivoDaFalhaDito |= comMotivo;

            if (texto.Length > 0)
                Fala.Pedir(texto, PrioridadeDaFala.Critica);
        }

        private void RepetirTelaDeFalha()
        {
            if (!MemoriaDaFalha.VersaoConhecidaDoJogo)
            {
                Fala.Pedir(Texto.De("Não sei ler a tela de falha nesta versão do jogo."));
                return;
            }

            EtapaDaFalha etapa = MemoriaDaFalha.Etapa;
            if (etapa == EtapaDaFalha.Nenhuma)
            {
                Fala.Pedir(Texto.De("Nenhuma tela de falha agora."));
                return;
            }

            bool pergunta = etapa == EtapaDaFalha.Confirmar || etapa == EtapaDaFalha.ConfirmarPular;
            string texto = pergunta
                ? TextoDaTelaDeFalha.Opcoes(etapa)
                : (TextoDaTelaDeFalha.Aviso() + " " + TextoDaTelaDeFalha.Opcoes(etapa)).Trim();
            Fala.Pedir(texto, PrioridadeDaFala.Critica);
        }
    }
}

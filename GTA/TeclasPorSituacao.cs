using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// As teclas que fazem coisas diferentes conforme a situação, pra tudo caber no
    /// teclado numérico. Cada tecla é uma ideia só, e o que ela faz depende de onde
    /// você está. Situação nova é uma linha na lista da tecla.
    ///
    /// - Ctrl+NumPad 8, o que tem por aí: numa câmera de olhar (celular, luneta,
    ///   câmera da missão), a vista; voando ou de paraquedas, a situação do voo;
    ///   debaixo d'água, o mergulho; senão, a vista.
    /// - Ctrl+NumPad 9, precisão: pilotando avião ou helicóptero, de paraquedas ou
    ///   com uma manobra de voo ligada, a manobra de voo; senão, no que a mira presa segura.
    /// - Ctrl+NumPad menos: com um menu de loja na tela, repete o menu; senão, o
    ///   próximo alvo do guia de manobra.
    /// - Ctrl+NumPad 1, a missão na tela: com a tela de falha, repete a tela; numa
    ///   missão com minigame, explica o minigame (dois toques: eco dos analógicos);
    ///   senão, diz que não tem tela de falha.
    ///
    /// Cada ação de dentro também existe sozinha em Acoes, sem tecla padrão, pra quem
    /// quiser uma tecla só pra ela no gtaAcessivel.json.
    /// </summary>
    public partial class ModPrincipal
    {
        private void VistaOuSituacao() => AcaoPorSituacao.FazerAPrimeira(new[]
        {
            new AcaoPorSituacao(() => CameraDeOlharAgora() != CameraDeOlhar.Nenhuma, ApertouTeclaDaVista),
            new AcaoPorSituacao(() => AlturaDeVoo.Medir(Game.Player.Character, out _), SituacaoOuTonsDeVoo),
            new AcaoPorSituacao(() => LeituraDaAgua.Mergulhando(Game.Player.Character, out _), GuiaNaAguaNaTecla),
            AcaoPorSituacao.Sempre(ApertouTeclaDaVista),
        });

        private void ManobraDeVooOuAlvoDaMira() => AcaoPorSituacao.FazerAPrimeira(new[]
        {
            new AcaoPorSituacao(NaHoraDaManobraDeVoo, ManobraDeVooDePrecisao),
            AcaoPorSituacao.Sempre(TrocarAlvoDaMira),
        });

        private void MenuDaLojaOuAlvoDaManobra() => AcaoPorSituacao.FazerAPrimeira(new[]
        {
            new AcaoPorSituacao(() => MemoriaDoMenuDaLoja.VersaoConhecidaDoJogo && MenuDaLojaVisivel(), RepetirMenuDaLoja),
            AcaoPorSituacao.Sempre(TrocarAlvoDaManobra),
        });

        private void TelaDeFalhaOuMinigame() => AcaoPorSituacao.FazerAPrimeira(new[]
        {
            new AcaoPorSituacao(TelaDeFalhaAbertaAgora, RepetirTelaDeFalha),
            new AcaoPorSituacao(() => MinigameRodando() != null, MinigameNaTecla),
            AcaoPorSituacao.Sempre(RepetirTelaDeFalha),
        });

        /// <summary>
        /// Quem pilota a aeronave, mesmo no chão, ou cai de paraquedas. Passageiro
        /// fica com a mira, pra arma da porta do helicóptero.
        /// </summary>
        private bool NaHoraDaManobraDeVoo()
        {
            if (ManobraDeVooLigada)
                return true;

            Ped eu = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            if (veiculo != null)
                return veiculo.IsAircraft && veiculo.Driver == eu;

            return AlturaDeVoo.DeParaquedas(eu);
        }

        /// <summary>Conferido na memória na hora, sem esperar o tick da tela de falha.</summary>
        private static bool TelaDeFalhaAbertaAgora() =>
            MemoriaDaFalha.VersaoConhecidaDoJogo && MemoriaDaFalha.Etapa != EtapaDaFalha.Nenhuma;
    }
}

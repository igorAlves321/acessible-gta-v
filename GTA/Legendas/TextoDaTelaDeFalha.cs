using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Monta o que a tela de falha de missão diz: o título, o motivo ("Lamar morreu")
    /// e cada opção com a tecla dela no jogo do jogador agora ("Tentar de novo: Enter.").
    /// Os textos vêm do jogo, no idioma dele; os do mod só entram se o jogo não tiver.
    /// </summary>
    internal static class TextoDaTelaDeFalha
    {
        // A tela de falha usa os controles dos menus, e não os do jogador a pé.
        private const int GrupoDosMenus = 2;

        // No controle, esses quatro controles dos menus são sempre os mesmos botões.
        private static readonly Dictionary<Control, string> BotaoNoControle = new Dictionary<Control, string>
        {
            [Control.FrontendAccept] = "A",
            [Control.FrontendCancel] = "B",
            [Control.FrontendX] = "X",
            [Control.FrontendY] = "Y",
        };

        /// <summary>O título e o motivo, ou só o título se a missão não deu motivo.</summary>
        public static string Aviso()
        {
            string titulo = DoJogo(MemoriaDaFalha.Minijogo ? "REPLAY_TMG" : "REPLAY_T") ?? Texto.De("Missão falhou.");
            string motivo = Motivo();
            return motivo == null ? Pontuado(titulo) : Pontuado(titulo) + " " + Pontuado(motivo);
        }

        /// <summary>
        /// As opções ou a pergunta da etapa, cada uma com a tecla. No aviso, as opções que vêm
        /// depois dele e como confirmar, porque nelas o jogo para e o mod não fala mais.
        /// </summary>
        public static string Opcoes(EtapaDaFalha etapa)
        {
            switch (etapa)
            {
                case EtapaDaFalha.Aviso:
                    string opcoes = Opcoes(MemoriaDaFalha.DepoisDoAviso);
                    return opcoes.Length == 0 ? "" : Juntar(opcoes, ComoConfirmar(), Texto.De("Eu fico mudo até você escolher."));

                case EtapaDaFalha.Opcoes:
                    return Juntar(
                        Opcao("REPLAY_RETRY", Texto.De("Tentar de novo"), Control.FrontendAccept),
                        Opcao("REPLAY_EXIT", Texto.De("Sair"), Control.FrontendCancel),
                        Pular());

                case EtapaDaFalha.OpcoesSemSair:
                    return MemoriaDaFalha.TemPontoDeControle
                        ? Juntar(
                            Opcao("REPLAY_RETRY", Texto.De("Tentar de novo"), Control.FrontendAccept),
                            Opcao("REPLAY_RESTART", Texto.De("Recomeçar a missão"), Control.FrontendY),
                            Pular())
                        : Juntar(
                            Opcao("REPLAY_RESTART", Texto.De("Recomeçar a missão"), Control.FrontendAccept),
                            Pular());

                case EtapaDaFalha.Confirmar:
                    return Pergunta(MemoriaDaFalha.PerguntaTemCerteza ? "REPLAY_AYS" : "REPLAY_REJ", Texto.De("Tem certeza?"));

                case EtapaDaFalha.ConfirmarPular:
                    return MemoriaDaFalha.PulaAMissaoToda
                        ? Pergunta("REPLAY_SKIPM", Texto.De("Pular a missão?"))
                        : Pergunta("REPLAY_SKIPS", Texto.De("Pular este trecho?"));

                default:
                    return "";
            }
        }

        /// <summary>O motivo no idioma do jogo, com a parte na lacuna, ou null se não há.</summary>
        private static string Motivo()
        {
            string chave = MemoriaDaFalha.Motivo;
            if (chave.Length == 0)
                return null;

            string parte = MemoriaDaFalha.Parte;
            IReadOnlyList<string> partes = parte.Length == 0
                ? Array.Empty<string>()
                : new[] { TextoDoJogo.ComPartes(parte, Array.Empty<string>()) };
            string motivo = TextoDoJogo.ComPartes(chave, partes);
            if (motivo == null)
                Log.Erro("Tela de falha: sem texto pro motivo " + chave + (parte.Length == 0 ? "" : " com " + parte) + ".");

            return string.IsNullOrEmpty(motivo) ? null : motivo;
        }

        private static string Pular() => MemoriaDaFalha.PodePular
            ? (MemoriaDaFalha.PulaAMissaoToda
                ? Opcao("REPLAY_SKIP_M", Texto.De("Pular a missão"), Control.FrontendX)
                : Opcao("REPLAY_SKIP_S", Texto.De("Pular este trecho"), Control.FrontendX))
            : null;

        /// <summary>Sair, pular e recomeçar do zero abrem uma pergunta antes; tentar de novo, não. Null se nada disso aparece.</summary>
        private static string ComoConfirmar()
        {
            bool temPergunta = MemoriaDaFalha.DepoisDoAviso == EtapaDaFalha.Opcoes || MemoriaDaFalha.PodePular
                || MemoriaDaFalha.TemPontoDeControle;
            return temPergunta
                ? Texto.De("Se o jogo pedir pra confirmar: {0} é sim, {1} é não.", Tecla(Control.FrontendAccept), Tecla(Control.FrontendCancel))
                : null;
        }

        private static string Pergunta(string chave, string reserva) => Juntar(
            Pontuado(DoJogo(chave) ?? reserva),
            Opcao("REPLAY_YES", Texto.De("Sim"), Control.FrontendAccept),
            Opcao("REPLAY_NO", Texto.De("Não"), Control.FrontendCancel));

        private static string Opcao(string chave, string reserva, Control controle) =>
            Texto.De("{0}: {1}.", DoJogo(chave) ?? reserva, Tecla(controle));

        private static string Tecla(Control controle) =>
            ControlesDoJogador.NoTecladoEMouse() ? TeclaDoJogo.De(controle, GrupoDosMenus) : BotaoNoControle[controle];

        /// <summary>Um texto curto do jogo, sem os códigos de cor, ou null se o jogo não tem.</summary>
        private static string DoJogo(string chave)
        {
            string texto = TextoDoJogo.DaChave(chave);
            return texto != null && texto.IndexOf('~') >= 0
                ? TextoDoJogo.ComPartes(chave, Array.Empty<string>())
                : texto;
        }

        // O leitor de tela faz a pausa certa entre o título e o motivo só com ponto no fim.
        private static string Pontuado(string texto)
        {
            texto = texto.Trim();
            return texto.Length == 0 || ".!?".IndexOf(texto[texto.Length - 1]) >= 0 ? texto : texto + ".";
        }

        private static string Juntar(params string[] partes) =>
            string.Join(" ", partes.Where(parte => !string.IsNullOrEmpty(parte)));
    }
}

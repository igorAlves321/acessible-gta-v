using System.Collections.Generic;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Compara duas leituras do jogo e diz o que mudou. Não chama o jogo: recebe os
    /// dois retratos prontos. Evento novo é um tipo em TipoDeEvento e uma comparação aqui.
    /// </summary>
    internal static class DetectorDeEventos
    {
        /// <summary>O destino andou mais que isso: é outro destino, não o mesmo marcador balançando.</summary>
        private const float MudancaDeDestinoM = 30f;

        /// <param name="antes">A leitura anterior, ou null na primeira.</param>
        public static List<EventoDoPiloto> Comparar(RetratoDoJogo antes, RetratoDoJogo agora)
        {
            var eventos = new List<EventoDoPiloto>();
            if (antes == null)
                return eventos;

            CompararEstrelas(antes, agora, eventos);
            CompararMissao(antes, agora, eventos);
            CompararDestino(antes, agora, eventos);
            CompararInimigos(antes, agora, eventos);
            CompararAlvo(antes, agora, eventos);
            return eventos;
        }

        private static void CompararEstrelas(RetratoDoJogo antes, RetratoDoJogo agora, List<EventoDoPiloto> eventos)
        {
            if (agora.Estrelas > antes.Estrelas)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.GanhouEstrelas, "estrelas " + antes.Estrelas + " -> " + agora.Estrelas));
            else if (agora.Estrelas == 0 && antes.Estrelas > 0)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.EstrelasZeraram, "estrelas zeraram"));
            else if (agora.Estrelas < antes.Estrelas)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.PerdeuEstrelas, "estrelas " + antes.Estrelas + " -> " + agora.Estrelas));

            if (agora.Estrelas == 0)
                return;
            if (agora.EstrelasPiscando && !antes.EstrelasPiscando)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.EstrelasComecaramAPiscar, "estrelas piscando: a polícia perdeu de vista"));
            else if (!agora.EstrelasPiscando && antes.EstrelasPiscando && antes.Estrelas > 0)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.EstrelasPararamDePiscar, "estrelas fixas de novo: a polícia achou"));
        }

        private static void CompararMissao(RetratoDoJogo antes, RetratoDoJogo agora, List<EventoDoPiloto> eventos)
        {
            if (agora.NaMissao && !antes.NaMissao)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.MissaoComecou, "missão começou"));
            else if (!agora.NaMissao && antes.NaMissao)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.MissaoAcabou, "missão acabou"));

            if (agora.Objetivo != null && agora.Objetivo != antes.Objetivo)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.ObjetivoMudou, "objetivo: " + agora.Objetivo));
        }

        private static void CompararDestino(RetratoDoJogo antes, RetratoDoJogo agora, List<EventoDoPiloto> eventos)
        {
            if (agora.Destino != null && antes.Destino == null)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.DestinoSurgiu, "destino surgiu"));
            else if (agora.Destino == null && antes.Destino != null)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.DestinoSumiu, "destino sumiu"));
            else if (agora.Destino != null
                && Geometria.Distancia2D(agora.Destino.Value, antes.Destino.Value) > MudancaDeDestinoM)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.DestinoMudou, "destino mudou de lugar"));
        }

        private static void CompararInimigos(RetratoDoJogo antes, RetratoDoJogo agora, List<EventoDoPiloto> eventos)
        {
            if (agora.Inimigos > 0 && antes.Inimigos == 0)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.InimigosApareceram, agora.Inimigos + " inimigos no mapa"));
            else if (agora.Inimigos == 0 && antes.Inimigos > 0)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.InimigosSumiram, "nenhum inimigo no mapa"));
        }

        private static void CompararAlvo(RetratoDoJogo antes, RetratoDoJogo agora, List<EventoDoPiloto> eventos)
        {
            AlvoNoRetrato a = antes.Alvo, b = agora.Alvo;
            if (b != null && a == null)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.AlvoSurgiu, "alvo surgiu, " + (b.APe ? "a pé" : "de carro")));
            else if (b == null && a != null)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.AlvoSumiu, "alvo sumiu, último lugar a " + a.Distancia.ToString("F0") + " m"));
            if (a == null || b == null)
                return;

            if (a.Visivel && !b.Visivel)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.AlvoSumiuDaVista, "alvo fora da vista"));
            else if (!a.Visivel && b.Visivel)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.AlvoVoltouAVista, "alvo à vista de novo"));
            if (a.APe != b.APe)
                eventos.Add(new EventoDoPiloto(TipoDeEvento.AlvoMudouDeVeiculo, b.APe ? "alvo desceu do veículo" : "alvo entrou num veículo"));
        }
    }
}

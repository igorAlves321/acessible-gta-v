namespace GtaAcessivel
{
    /// <summary>O modo escolhido e por quê, pro diário.</summary>
    internal sealed class Decisao
    {
        public Decisao(ModoDoPiloto modo, string motivo, bool comPoliciaAtras = false)
        {
            Modo = modo;
            Motivo = motivo;
            ComPoliciaAtras = comPoliciaAtras;
        }

        public ModoDoPiloto Modo { get; }

        public string Motivo { get; }

        /// <summary>
        /// A polícia está atrás, mas a missão manda outra coisa (perseguir, ir ao
        /// destino): o piloto faz as duas, seguindo a missão.
        /// </summary>
        public bool ComPoliciaAtras { get; }
    }

    /// <summary>
    /// Escolhe o modo do piloto a partir do retrato do jogo, sem chamar o jogo. A
    /// ordem de prioridade é polícia, alvo, destino; a ficha da missão pode mudar a
    /// da polícia. O perigo de morte e o combate entram aqui como regras novas, na
    /// frente das outras.
    /// </summary>
    internal static class DecisorDoPiloto
    {
        /// <param name="fugirLigado">A opção "Fugir da polícia" do menu Piloto.</param>
        public static Decisao Decidir(RetratoDoJogo retrato, bool fugirLigado)
        {
            bool policia = retrato.Estrelas > 0;
            if (policia)
            {
                string motivoDeFugir = MotivoPraFugir(retrato, fugirLigado);
                if (motivoDeFugir != null)
                    return retrato.EstrelasPiscando
                        ? new Decisao(ModoDoPiloto.SeEsconder, motivoDeFugir + "; estrelas piscando, a polícia perdeu de vista")
                        : new Decisao(ModoDoPiloto.FugirDaPolicia, motivoDeFugir);
            }

            if (retrato.Alvo != null)
                return new Decisao(ModoDoPiloto.Perseguir, "alvo marcado andando" + PoliciaJunto(policia), policia);

            if (retrato.Destino != null)
                return new Decisao(ModoDoPiloto.IrAoDestino, "destino no mapa" + PoliciaJunto(policia), policia);

            // Fora de missão, sem destino, o carro passeia: foi o jogador que pediu.
            if (!retrato.NaMissao)
                return new Decisao(ModoDoPiloto.IrAoDestino, "fora de missão e sem destino: passeio");

            return new Decisao(ModoDoPiloto.SemObjetivo, "missão sem destino nem alvo que eu entenda");
        }

        /// <summary>Por que fugir, ou null se a polícia não é o mais importante agora.</summary>
        private static string MotivoPraFugir(RetratoDoJogo retrato, bool fugirLigado)
        {
            // Desligada no menu, a fuga não liga nem com ficha: quem manda é o jogador.
            if (!fugirLigado || retrato.Ficha.Policia == PoliciaNaFicha.Ignorar)
                return null;
            if (retrato.Ficha.Policia == PoliciaNaFicha.Fugir)
                return "a ficha da missão manda fugir";
            if (!retrato.NaMissao)
                return "polícia atrás, fora de missão";
            if (retrato.ObjetivoMandaDespistar)
                return "o objetivo manda despistar a polícia";

            // Em missão, as estrelas podem fazer parte dela: só foge se não há pra onde ir.
            return retrato.Destino == null && retrato.Alvo == null ? "polícia atrás e a missão sem destino" : null;
        }

        private static string PoliciaJunto(bool policia) => policia ? ", com a polícia atrás (a missão vem antes)" : "";
    }
}

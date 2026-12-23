namespace GtaAcessivel
{
    internal enum PoliciaNaFicha
    {
        /// <summary>A regra de sempre: fora de missão foge; em missão, só se ela manda ou não há destino.</summary>
        Padrao,

        /// <summary>Nunca foge: as estrelas são parte da missão.</summary>
        Ignorar,

        /// <summary>Foge mesmo com destino: a missão quer despistar antes de seguir.</summary>
        Fugir,
    }

    /// <summary>
    /// O ajuste de uma missão que foge da regra, lido de fichas-de-missao.txt. Assim
    /// a exceção fica num arquivo, não no código. Opção nova é uma propriedade aqui e
    /// uma linha em FichasDeMissao.Aplicar.
    /// </summary>
    internal sealed class FichaDaMissao
    {
        public static readonly FichaDaMissao Padrao = new FichaDaMissao(null);

        public FichaDaMissao(string script)
        {
            Script = script;
        }

        /// <summary>O nome do script da missão no jogo (ex.: "armenian1"), ou null na ficha padrão.</summary>
        public string Script { get; }

        public PoliciaNaFicha Policia { get; set; } = PoliciaNaFicha.Padrao;
    }
}

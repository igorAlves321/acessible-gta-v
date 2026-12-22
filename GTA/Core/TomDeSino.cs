namespace GtaAcessivel
{
    /// <summary>Uma das notas que soam juntas num sino. Cada uma some no seu tempo.</summary>
    public struct ParcialDoSino
    {
        /// <summary>Em Hz.</summary>
        public float Frequencia;

        /// <summary>Força no começo, de 0 a 1.</summary>
        public float Forca;

        /// <summary>Segundos até cair pra um terço da força.</summary>
        public float Queda;

        public ParcialDoSino(float frequencia, float forca, float queda)
        {
            Frequencia = frequencia;
            Forca = forca;
            Queda = queda;
        }
    }

    /// <summary>Um toque que bate e vai sumindo, feito de várias notas juntas.</summary>
    public struct TomDeSino
    {
        public ParcialDoSino[] Parciais;

        /// <summary>Duração em segundos, contando o sumiço.</summary>
        public float Duracao;

        /// <summary>Multiplica todas as notas: 1 = como é, acima disso mais agudo.</summary>
        public float Nota;

        /// <summary>De 0 a 1.</summary>
        public float Volume;

        /// <summary>-1 = só esquerda, 0 = meio, 1 = só direita.</summary>
        public float Lado;

        /// <summary>Silêncio antes do toque, em segundos.</summary>
        public float Atraso;
    }
}

namespace GtaAcessivel
{
    /// <summary>Usar o menu do mod pelo controle, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDoControle
    {
        /// <summary>O atalho abre o menu do mod no controle.</summary>
        public bool Ligado { get; set; } = true;

        /// <summary>
        /// Botões apertados juntos, separados por "+". Segure o primeiro e aperte o outro.
        /// Valem R1, R2, R3, L1, L2, L3, A, B, X, Y, e os nomes do Xbox (RB, RT, RS, LB, LT, LS).
        /// </summary>
        public string Atalho { get; set; } = AtalhoDoControle.Padrao;
    }
}

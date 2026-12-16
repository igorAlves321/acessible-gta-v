namespace GtaAcessivel.Recursos
{
    /// <summary>
    /// Um recurso do mod (localização, navegação, alvos, menus...).
    /// Cada recurso fica no seu arquivo e é registrado no ModPrincipal.
    /// </summary>
    public interface IRecurso
    {
        /// <summary>Chamado a cada frame do jogo. Mantenha leve.</summary>
        void AoTick();

        /// <summary>
        /// Chamado quando uma ação configurada é disparada.
        /// Retorna true se o recurso tratou a ação.
        /// </summary>
        bool AoAcionar(string acao);
    }
}

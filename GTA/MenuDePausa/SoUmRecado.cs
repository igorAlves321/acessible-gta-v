namespace GtaAcessivel
{
    /// <summary>Uma categoria sem lista que o mod leia: só um recado sobre ela.</summary>
    internal sealed class SoUmRecado : ConteudoDoMenu
    {
        private readonly string _recado;

        public SoUmRecado(string recado)
        {
            _recado = recado;
        }

        public override string AoFocar() => Texto.De(_recado);
    }
}

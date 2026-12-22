namespace GtaAcessivel
{
    /// <summary>
    /// Os tons dos perigos a pé e o bipe que guia até o item. O radar usa bipes de até 60 ms quase sem
    /// deslizar, e o bipe do alvo é um sininho que não desliza: estes são longos, ou
    /// deslizam muito, pra não se confundirem. Os do assistente só tocam no carro.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Uma nota longa que despenca.</summary>
        private void TocarTomDeQueda() => TocarNosArredores(new Tom
        {
            Frequencia = 1000f,
            FrequenciaFinal = 250f,
            Duracao = 0.4f,
            Onda = FormaDeOnda.Seno,
        });

        /// <summary>Uma nota grave e longa.</summary>
        private void TocarTomDeAgua() => TocarNosArredores(new Tom
        {
            Frequencia = 130f,
            Duracao = 0.5f,
            Onda = FormaDeOnda.Triangulo,
        });

        /// <summary>Duas notas que sobem, do lado de onde o veículo vem.</summary>
        private void TocarTomDeVeiculoVindo(float lado)
        {
            var tom = new Tom
            {
                Frequencia = 800f,
                FrequenciaFinal = 1300f,
                Duracao = 0.12f,
                Lado = lado,
                Onda = FormaDeOnda.Triangulo,
            };
            TocarNosArredores(tom);

            tom.Atraso = 0.17f;
            TocarNosArredores(tom);
        }

        /// <summary>
        /// Um "plim" agudo, curto e que sobe um pouco, do lado do item. Mais grave
        /// quando o item fica pra trás, porque o lado do fone não diz frente ou trás.
        /// </summary>
        private void TocarBipeDoItem(float lado, bool atras) => TocarNosArredores(new Tom
        {
            Frequencia = atras ? 1100f : 1800f,
            FrequenciaFinal = atras ? 1300f : 2100f,
            Duracao = 0.07f,
            Lado = lado,
            Onda = FormaDeOnda.Seno,
        });

        private void TocarNosArredores(Tom tom)
        {
            tom.Volume = Numeros.Limitar01(_config.Arredores.VolumeDosTons);
            if (tom.Volume > 0f)
                Tons.Tocar(tom);
        }
    }
}

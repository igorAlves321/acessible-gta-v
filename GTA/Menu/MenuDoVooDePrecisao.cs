using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu "Voo de precisão": a situação, os tons de voo e as manobras que pedem
    /// chegar num ponto exato. Item novo é uma linha em ItensDoVooDePrecisao.
    /// </summary>
    public partial class ModPrincipal
    {
        private static readonly float[] VolumesDosTonsDeVoo = { 0.1f, 0.2f, 0.3f, 0.5f, 0.7f, 1f };

        private MenuFalado CriarMenuDoVooDePrecisao() =>
            new MenuFalado("Voo de precisão", ItensDoVooDePrecisao().ToArray());

        private List<ItemDeMenu> ItensDoVooDePrecisao() => new List<ItemDeMenu>
        {
            new ItemDeMenu("Situação", LerSituacaoDoVoo),
            OpcaoSalva.Criar("Tons de voo", () => Precisao.TonsDeVoo, ligado =>
            {
                Precisao.TonsDeVoo = ligado;
                if (ligado)
                    Tons.TentarDeNovo();
            }),
            ItemDeMenu.Escolha("Volume dos tons de voo", () => Precisao.VolumeDosTons, volume =>
            {
                Precisao.VolumeDosTons = volume;
                _config.Salvar();
            }, VolumesDosTonsDeVoo, volume => Numeros.Porcentagem(volume, 1f)),
        };
    }
}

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
        private static readonly int[] AlturasDoPairar = { 2, 4, 6, 8, 10, 15, 20, 30, 50 };
        private static readonly int[] AlturasPraAbrirOParaquedas = { 100, 150, 200, 250, 300, 400 };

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
            ItemDeMenu.Comando("Pairar sobre o alvo", PairarSobreOAlvo,
                () => TextoDeEstado.LigadoOuDesligado(_jeitoDoPiloto == _pairar)),
            ItemDeMenu.Escolha("Altura do pairar", () => Precisao.AlturaDoPairar, altura =>
            {
                Precisao.AlturaDoPairar = altura;
                _config.Salvar();
            }, AlturasDoPairar, altura => TextoDeDistancia.Metros(altura)),
            ItemDeMenu.Comando("Engatar com o gancho", EngatarComOGancho,
                () => TextoDeEstado.LigadoOuDesligado(_jeitoDoPiloto == _engatarComGancho)),
            ItemDeMenu.Comando("Soltar a carga", SoltarCarga),
            ItemDeMenu.Comando("Baixar ou recolher o gancho", BaixarOuRecolherGancho),
            ItemDeMenu.Comando("Encostar no avião alvo", EncostarNoAviaoAlvo,
                () => TextoDeEstado.LigadoOuDesligado(_jeitoDoPiloto == _encostarNoAviao)),
            ItemDeMenu.Comando("Pouso guiado de paraquedas", AlternarPousoGuiado,
                () => TextoDeEstado.LigadoOuDesligado(_pousoGuiado.Ativo)),
            OpcaoSalva.Criar("Avisar pra abrir o paraquedas", () => Precisao.AvisarPraAbrirOParaquedas,
                ligado => Precisao.AvisarPraAbrirOParaquedas = ligado),
            ItemDeMenu.Escolha("Altura pra abrir o paraquedas", () => Precisao.AlturaPraAbrirOParaquedas, altura =>
            {
                Precisao.AlturaPraAbrirOParaquedas = altura;
                _config.Salvar();
            }, AlturasPraAbrirOParaquedas, altura => TextoDeDistancia.Metros(altura)),
        };
    }
}

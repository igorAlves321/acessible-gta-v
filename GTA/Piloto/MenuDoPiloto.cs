using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu "Piloto": como o piloto de carro dirige e por onde ele passa. As
    /// escolhas ficam na configuração, em Direcao.
    /// </summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDoPiloto() => new MenuFalado("Piloto",
            ItemDeMenu.Comando("Estilo do piloto de carro", TrocarEstiloDoPiloto,
                () => EstilosDoPiloto.Nome(_config.Direcao.EstiloDoPiloto)),
            OpcaoDoPiloto("Evitar rodovias", d => d.EvitarRodovias, (d, ligado) => d.EvitarRodovias = ligado),
            OpcaoDoPiloto("Estradas de terra e estacionamentos",
                d => d.UsarEstradasDeTerra, (d, ligado) => d.UsarEstradasDeTerra = ligado));

        /// <summary>Calmo, ágil, corrida, e de volta ao calmo.</summary>
        private void TrocarEstiloDoPiloto()
        {
            EstiloDoPiloto novo = EstilosDoPiloto.Seguinte(_config.Direcao.EstiloDoPiloto);
            _config.Direcao.EstiloDoPiloto = novo;
            _config.Salvar();
            Fala.Pedir(Texto.De("Estilo do piloto de carro") + ": " + EstilosDoPiloto.Nome(novo) + ". "
                + EstilosDoPiloto.Explicacao(novo) + AvisoDeValerSoDepois());
        }

        /// <summary>Escolher liga ou desliga, salva e fala o estado novo.</summary>
        private ItemDeMenu OpcaoDoPiloto(string nome, Func<ConfiguracaoDaDirecao, bool> ler,
            Action<ConfiguracaoDaDirecao, bool> gravar)
        {
            return ItemDeMenu.Comando(nome, () =>
            {
                bool ligado = !ler(_config.Direcao);
                gravar(_config.Direcao, ligado);
                _config.Salvar();
                Fala.Pedir(Texto.De(nome) + ": " + LigadoOuDesligado(ligado) + "." + AvisoDeValerSoDepois());
            }, () => LigadoOuDesligado(ler(_config.Direcao)));
        }

        /// <summary>
        /// O piloto de carro lê o estilo e o caminho só ao ligar. A perseguição lê
        /// o estilo o tempo todo, então nela a escolha já vale.
        /// </summary>
        private string AvisoDeValerSoDepois() => _jeitoDoPiloto is PilotoDeCarro
            ? " " + Texto.De("Vale quando você ligar o piloto de novo.")
            : "";
    }
}

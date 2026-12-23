using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu "Piloto": manobras que o piloto faz sozinho, o que ele resolve e por
    /// onde passa. As escolhas ficam na configuração, em Direcao.
    /// </summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDoPiloto() => new MenuFalado("Piloto",
            ItemDeMenu.Comando("Estacionar na vaga mais perto", EstacionarNaVagaMaisPerto),
            ItemDeMenu.Comando("Engatar o reboque mais perto", EngatarReboqueMaisPerto),
            ItemDeMenu.Comando("Pousar o avião", PousarOAviao),
            OpcaoSalva.Criar("Continuar no próximo objetivo",
                () => _config.Direcao.PilotoSegueObjetivos, ligado => _config.Direcao.PilotoSegueObjetivos = ligado),
            OpcaoSalva.Criar("Pegar o carro sozinho",
                () => _config.Direcao.PilotoEntraNoVeiculo, ligado => _config.Direcao.PilotoEntraNoVeiculo = ligado),
            OpcaoSalva.Criar("Descer e terminar a pé",
                () => _config.Direcao.PilotoTerminaAPe, ligado => _config.Direcao.PilotoTerminaAPe = ligado),
            OpcaoSalva.Criar("Fugir da polícia",
                () => _config.Direcao.FugirDaPolicia, ligado => _config.Direcao.FugirDaPolicia = ligado),
            OpcaoSalva.Criar("Tirar o carro preso",
                () => _config.Direcao.PilotoTiraCarroPreso, ligado => _config.Direcao.PilotoTiraCarroPreso = ligado),
            OpcaoSalva.Criar("Pegar itens no caminho",
                () => _config.Direcao.PilotoPegaItens, ligado => _config.Direcao.PilotoPegaItens = ligado),
            OpcaoSalva.Criar("Calar avisos com o piloto",
                () => _config.Direcao.CalarAvisosComPiloto, ligado => _config.Direcao.CalarAvisosComPiloto = ligado),
            OpcaoDoPiloto("Evitar rodovias", d => d.EvitarRodovias, (d, ligado) => d.EvitarRodovias = ligado),
            OpcaoDoPiloto("Estradas de terra e estacionamentos",
                d => d.UsarEstradasDeTerra, (d, ligado) => d.UsarEstradasDeTerra = ligado));

        /// <summary>Escolher liga ou desliga, salva e fala o estado novo.</summary>
        private ItemDeMenu OpcaoDoPiloto(string nome, Func<ConfiguracaoDaDirecao, bool> ler,
            Action<ConfiguracaoDaDirecao, bool> gravar)
        {
            return ItemDeMenu.Opcao(nome, () => ler(_config.Direcao), ligado =>
            {
                gravar(_config.Direcao, ligado);
                _config.Salvar();
            },
            // O caminho só é lido quando um piloto de carro começa, então nenhum piloto ligado muda agora.
            () => _pilotoLigado ? AvisoDeValerSoDepois().Trim() : null);
        }

        private static string AvisoDeValerSoDepois() => " " + Texto.De("Vale quando você ligar o piloto de novo.");
    }
}

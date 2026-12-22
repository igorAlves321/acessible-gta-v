using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu "Piloto": manobras que o piloto faz sozinho, como dirige e por onde
    /// passa. As escolhas ficam na configuração, em Direcao.
    /// </summary>
    public partial class ModPrincipal
    {
        private MenuFalado CriarMenuDoPiloto() => new MenuFalado("Piloto",
            ItemDeMenu.Comando("Estacionar na vaga mais perto", EstacionarNaVagaMaisPerto),
            ItemDeMenu.Comando("Engatar o reboque mais perto", EngatarReboqueMaisPerto),
            ItemDeMenu.Comando("Pousar o avião", PousarOAviao),
            ItemDeMenu.Comando("Estilo do piloto de carro", TrocarEstiloDoPiloto,
                () => EstilosDoPiloto.Nome(_config.Direcao.EstiloDoPiloto)),
            OpcaoSalva.Criar("Continuar no próximo objetivo",
                () => _config.Direcao.PilotoSegueObjetivos, ligado => _config.Direcao.PilotoSegueObjetivos = ligado),
            OpcaoSalva.Criar("Pegar o carro sozinho",
                () => _config.Direcao.PilotoEntraNoVeiculo, ligado => _config.Direcao.PilotoEntraNoVeiculo = ligado),
            OpcaoSalva.Criar("Descer e terminar a pé",
                () => _config.Direcao.PilotoTerminaAPe, ligado => _config.Direcao.PilotoTerminaAPe = ligado),
            OpcaoSalva.Criar("Fugir da polícia",
                () => _config.Direcao.FugirDaPolicia, ligado => _config.Direcao.FugirDaPolicia = ligado),
            OpcaoSalva.Criar("Pegar itens no caminho",
                () => _config.Direcao.PilotoPegaItens, ligado => _config.Direcao.PilotoPegaItens = ligado),
            OpcaoSalva.Criar("Calar avisos com o piloto",
                () => _config.Direcao.CalarAvisosComPiloto, ligado => _config.Direcao.CalarAvisosComPiloto = ligado),
            OpcaoDoPiloto("Evitar rodovias", d => d.EvitarRodovias, (d, ligado) => d.EvitarRodovias = ligado),
            OpcaoDoPiloto("Estradas de terra e estacionamentos",
                d => d.UsarEstradasDeTerra, (d, ligado) => d.UsarEstradasDeTerra = ligado));

        /// <summary>Calmo, ágil, jogador, corrida, e de volta ao calmo.</summary>
        private void TrocarEstiloDoPiloto()
        {
            EstiloDoPiloto novo = EstilosDoPiloto.Seguinte(_config.Direcao.EstiloDoPiloto);
            _config.Direcao.EstiloDoPiloto = novo;
            _config.Salvar();
            Fala.Pedir(Texto.De("Estilo do piloto de carro") + ": " + EstilosDoPiloto.Nome(novo) + ". "
                + EstilosDoPiloto.Explicacao(novo) + (_jeitoDoPiloto is PilotoDeCarro ? AvisoDeValerSoDepois() : ""));
        }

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

        /// <summary>
        /// O piloto de carro lê o estilo só ao ligar; a perseguição lê o tempo todo,
        /// então nela a escolha do estilo já vale. Quem chama decide quando avisar.
        /// </summary>
        private static string AvisoDeValerSoDepois() => " " + Texto.De("Vale quando você ligar o piloto de novo.");
    }
}

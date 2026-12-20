namespace GtaAcessivel
{
    /// <summary>
    /// Liga os extras ao ciclo do mod. Cada um tem os seus arquivos:
    /// - Tumulto.cs, FaseDoTumulto.cs, BrigasDeRua.cs, Briga.cs e EscolhaDeBrigoes.cs.
    /// - AvisoDeFogo.cs, VigiaDeFogo.cs, LeitorDeFogo.cs e ApagadorDeFogo.cs.
    /// - IncendiosFlorestais.cs, IncendioNoMato.cs, LugarDeIncendio.cs e FogoQueViraIncendio.cs.
    /// - Consumo.cs, Cardapio.cs, Consumivel.cs, Intoxicacao.cs, Medidor.cs, EfeitoDoAlcool.cs,
    ///   EfeitoDaCannabis.cs, GestoDeConsumo.cs e AndarDeBebado.cs.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly Tumulto _tumulto = new Tumulto(DescreverPosicao);
        private readonly Consumo _consumo = new Consumo();
        private readonly ApagadorDeFogo _apagador = new ApagadorDeFogo();
        private readonly IncendiosFlorestais _incendios = new IncendiosFlorestais();
        private ParteDoTick _avisoDeFogo;

        private ParteDoTick AvisoDeFogo => _avisoDeFogo ??= new ParteDoTick("no aviso de fogo", TickAvisoDeFogo);

        /// <summary>Chamado a cada tick pelo ModPrincipal, antes do combate.</summary>
        private void TickExtras()
        {
            // No menu de pausa sem pausa o jogo continua, mas a fala é do menu.
            Proteger("no tumulto", () => _tumulto.Tick(MenuDePausaAberto), _tumulto.Desfazer);
            Proteger("no efeito do que você consumiu", _consumo.Tick, _consumo.Desfazer);
            Proteger("ao apagar o fogo", _apagador.Tick, _apagador.Desistir);
            Proteger("nos incêndios florestais", TickIncendiosFlorestais, DesligarIncendiosFlorestais);
            AvisoDeFogo.Rodar();
        }

        private void EncerrarExtras()
        {
            // O erro de um não pode deixar o outro sem desfazer.
            Limpeza.Tentar("o tumulto", _tumulto.Desfazer);
            Limpeza.Tentar("o efeito do que você consumiu", _consumo.Desfazer);
            Limpeza.Tentar("o incêndio no mato", _incendios.Desfazer);
        }

        private void TickIncendiosFlorestais()
        {
            _incendios.Tick(_config.Extras.IncendiosFlorestais, _config.Extras.FogoPertoViraIncendio,
                _config.Extras.MinutosEntreIncendios, MenuDePausaAberto);
        }

        /// <summary>Depois de um erro, apaga o que acendeu e não tenta de novo até o jogador ligar.</summary>
        private void DesligarIncendiosFlorestais()
        {
            _config.Extras.IncendiosFlorestais = false;
            _config.Extras.FogoPertoViraIncendio = false;
            _incendios.Desfazer();
            Fala.Pedir(Texto.De("Incêndios florestais desligados."));
        }
    }
}

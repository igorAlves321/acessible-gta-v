using GTA;

namespace GtaAcessivel
{
    /// <summary>O que sai da arma: os sons de acerto e os avisos de munição.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoRetornoDeTiroMs = 100;
        private const int IntervaloDaMunicaoMs = 150;

        private readonly Intervalo _conferenciaDeTiros = new Intervalo(IntervaloDoRetornoDeTiroMs);
        private readonly Intervalo _conferenciaDeMunicao = new Intervalo(IntervaloDaMunicaoMs);
        private readonly RetornoDeTiro _retornoDeTiro = new RetornoDeTiro();
        private readonly VigiaDeMunicao _vigiaDeMunicao = new VigiaDeMunicao();

        private void TickRetornoDeTiro()
        {
            if (!_conferenciaDeTiros.Passou(Game.GameTime))
                return;

            // Confere mesmo com os sons desligados, pra não tocar acerto velho ao ligar.
            ResultadoDoTiro resultado = _retornoDeTiro.Conferir(Game.Player.Character, Game.GameTime);
            if (_config.Combate.TonsDeAcerto)
                TocarRetornoDeTiro(resultado, Numeros.Limitar01(_config.Combate.Volume));
        }

        /// <summary>O mais importante ganha, pra um tiro de escopeta em três pessoas não virar ruído.</summary>
        private static void TocarRetornoDeTiro(ResultadoDoTiro resultado, float volume)
        {
            bool cabeca = resultado.HasFlag(ResultadoDoTiro.Cabeca);
            bool morte = resultado.HasFlag(ResultadoDoTiro.Morte);

            if (morte && cabeca)
                SonsDoCombate.MorteComTiroNaCabeca(volume);
            else if (morte)
                SonsDoCombate.Morte(volume);
            else if (cabeca)
                SonsDoCombate.TiroNaCabeca(volume);
            else if (resultado.HasFlag(ResultadoDoTiro.Acerto))
                SonsDoCombate.Acerto(volume);
        }

        private void TickMunicao()
        {
            if (!_conferenciaDeMunicao.Passou(Game.GameTime))
                return;

            Weapon arma = Game.Player.Character.Weapons.Current;

            // Celular e outras coisas na mão são "arma" pro jogo, mas sem grupo. Ignorar
            // aqui faz guardar o celular não virar uma troca: quem já estava desarmado
            // não ouve "desarmado" de novo, e quem perdeu a arma ouve.
            if (arma.Group == 0)
                return;

            AvisoDeMunicao aviso = _vigiaDeMunicao.Atualizar(arma);
            if (_config.Combate.AvisarMunicao)
                FalarDaMunicao(aviso, arma);
        }

        private static void FalarDaMunicao(AvisoDeMunicao aviso, Weapon arma)
        {
            switch (aviso)
            {
                case AvisoDeMunicao.TrocouDeArma:
                    FalarTrocaDeArma(arma);
                    break;
                case AvisoDeMunicao.PenteBaixo:
                    Fala.Pedir(Texto.De("Pente baixo, {0}.", arma.AmmoInClip));
                    break;
                case AvisoDeMunicao.PenteVazio:
                    Fala.Pedir(Texto.De("Pente vazio."));
                    break;
                case AvisoDeMunicao.MunicaoAcabou:
                    Fala.Pedir(Texto.De("Acabou a munição."), PrioridadeDaFala.Critica);
                    break;
            }
        }

        private static void FalarTrocaDeArma(Weapon arma)
        {
            // Entrar num veículo guarda a arma sozinho; isso não é uma troca.
            if (arma.Group == WeaponGroup.Unarmed && Game.Player.Character.IsInVehicle())
                return;

            Fala.Pedir(NomeEMunicao(arma) + ".");
        }

        private static string NomeEMunicao(Weapon arma)
        {
            bool temMunicao = Armas.EhDeFogo(arma) || arma.Group == WeaponGroup.Thrown;
            return Armas.Nome(arma) + (temMunicao ? ", " + Armas.Municao(arma) : "");
        }
    }
}

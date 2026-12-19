using GTA;

namespace GtaAcessivel
{
    /// <summary>Ajuda de mira: diz quem está na mira e, se o jogador quiser, prende a mira num inimigo.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaMiraMs = 50;

        private readonly Intervalo _leituraDaMira = new Intervalo(IntervaloDaMiraMs);
        private readonly VigiaDaMira _vigiaDaMira = new VigiaDaMira();
        private readonly MiraPresa _miraPresa = new MiraPresa();

        private void TickMira()
        {
            SegurarMira();

            if (!_leituraDaMira.Passou(Game.GameTime))
                return;

            Ped naMira = PessoaNaMira();

            // Alvo fora do raio da varredura (tiro de longe) também precisa do som de acerto.
            if (naMira != null)
                _retornoDeTiro.Acompanhar(naMira, Game.Player.Character);

            if (_config.Combate.FalarNaMira)
                FalarDaMira(naMira);
        }

        private void SegurarMira()
        {
            if (!PodePrenderMira())
            {
                _miraPresa.Soltar();
                return;
            }

            switch (_miraPresa.Atualizar(Game.Player.Character, InimigosVivos(), Game.GameTime))
            {
                case MudancaDaMira.Prendeu:
                    _vigiaDaMira.JaFalou(_miraPresa.Alvo, Game.GameTime);
                    Fala.Pedir("Mira presa. " + DescreverAlvo(_miraPresa.Alvo) + ".");
                    break;
                case MudancaDaMira.PerdeuDeVista:
                    Fala.Pedir("Perdi o alvo de vista.");
                    break;
            }
        }

        private bool PodePrenderMira()
        {
            if (!_config.Combate.PrenderMira || !Game.IsControlPressed(Control.Aim) || !Game.Player.IsAiming)
                return false;

            Ped eu = Game.Player.Character;
            if (eu.IsInVehicle() || !InimigosEmDia)
                return false;

            // O lança-mísseis teleguiado tem a trava dele.
            Weapon arma = eu.Weapons.Current;
            return Armas.EhDeFogo(arma) && arma.Hash != WeaponHash.HomingLauncher;
        }

        /// <summary>Quem está na mira livre ou na mira automática do jogo. Num veículo, o motorista.</summary>
        private static Ped PessoaNaMira()
        {
            Entity alvo = Game.Player.TargetedEntity ?? Game.Player.LockedOnEntity;
            if (alvo is Vehicle veiculo && veiculo.Exists())
                alvo = veiculo.Driver;

            return alvo is Ped pessoa && pessoa.Exists() ? pessoa : null;
        }

        private void FalarDaMira(Ped naMira)
        {
            switch (_vigiaDaMira.Atualizar(naMira, Game.GameTime))
            {
                case AvisoDaMira.AlvoNovo:
                    string inimigo = InimigosVivos().Contains(naMira) ? "Inimigo. " : "";
                    Fala.Pedir(inimigo + DescreverAlvo(naMira) + ".");
                    break;
                case AvisoDaMira.AlvoMorreu:
                    Fala.Pedir("Alvo morto.");
                    break;
            }
        }

        private static string DescreverAlvo(Ped pessoa)
        {
            float distancia = Game.Player.Character.Position.DistanceTo(pessoa.Position);
            string veiculo = pessoa.IsInVehicle() ? " no veículo" : "";
            string morte = pessoa.IsDead ? ", sem vida" : "";
            return QuemEPessoa(pessoa) + veiculo + morte + ", " + TextoDeDistancia.Metros(distancia);
        }
    }
}

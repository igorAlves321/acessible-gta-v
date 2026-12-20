using GTA;

namespace GtaAcessivel
{
    /// <summary>Ajuda de mira: diz quem está na mira e, se o jogador quiser, prende a mira num inimigo.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaMiraMs = 50;

        /// <summary>O mesmo inimigo preso de novo antes disso não precisa ser descrito outra vez.</summary>
        private const int LembrancaDoAlvoPresoMs = 5000;

        private readonly Intervalo _leituraDaMira = new Intervalo(IntervaloDaMiraMs);
        private readonly VigiaDaMira _vigiaDaMira = new VigiaDaMira();
        private readonly MiraPresa _miraPresa = new MiraPresa();
        private readonly PuxaoDaCamera _puxaoDaCamera = new PuxaoDaCamera();
        private Ped _alvoDescrito;
        private int _alvoDescritoEm;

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
                    // O mouse ainda pode estar andando de quando o jogador procurava o alvo.
                    _puxaoDaCamera.Desarmar();
                    _vigiaDaMira.JaFalou(_miraPresa.Alvo, Game.GameTime);
                    FalarAlvoPreso(_miraPresa.Alvo, Game.GameTime);
                    break;
                case MudancaDaMira.PerdeuDeVista:
                    Fala.Pedir(Texto.De("Perdi o alvo de vista."));
                    break;
                case MudancaDaMira.NaoEhMaisInimigo:
                    Fala.Pedir(Texto.De("Mira solta."));
                    break;
            }

            if (_miraPresa.Alvo != null && _config.Combate.TrocarParteDoCorpo)
                TrocarParteDaMira();
        }

        /// <summary>Puxão pra esquerda sobe pelo corpo do alvo, pra direita desce.</summary>
        private void TrocarParteDaMira()
        {
            int sentido = _puxaoDaCamera.Ler(Game.GameTime);
            if (sentido == 0)
                return;

            _miraPresa.TrocarParte(sentido, Game.Player.Character);
            ParteDoCorpo parte = _miraPresa.ParteEscolhida;
            SonsDoCombate.ParteDoCorpo(parte.Altura, Numeros.Limitar01(_config.Combate.Volume));

            string texto = _miraPresa.EscolhidaEscondida
                ? Texto.De("{0}, atrás de um veículo.", Texto.De(parte.Nome))
                : Texto.De(parte.Nome) + ".";

            // Foi o jogador que pediu: corta o que estiver sendo lido, como uma tecla.
            Fala.ResponderTecla(() => Fala.Pedir(texto));
        }

        private void FalarAlvoPreso(Ped alvo, int agora)
        {
            bool descritoHaPouco = alvo == _alvoDescrito && agora - _alvoDescritoEm < LembrancaDoAlvoPresoMs;
            _alvoDescrito = alvo;
            _alvoDescritoEm = agora;
            if (descritoHaPouco)
            {
                Fala.Pedir(Texto.De("Presa de novo."));
                return;
            }

            // A parte só é dita quando o jogador trocou: o peito é o normal.
            ParteDoCorpo parte = _miraPresa.ParteEscolhida;
            string onde = parte == ParteDoCorpo.Todas[ParteDoCorpo.Peito] ? "" : " " + Texto.De(parte.Nome) + ".";
            Fala.Pedir(Texto.De("Mira presa. {0}.", DescreverAlvo(alvo)) + onde);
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
                    string inimigo = InimigosVivos().Contains(naMira) ? Texto.De("Inimigo.") + " " : "";
                    Fala.Pedir(inimigo + DescreverAlvo(naMira) + ".");
                    break;
                case AvisoDaMira.AlvoMorreu:
                    Fala.Pedir(Texto.De("Alvo morto."));
                    break;
            }
        }

        private static string DescreverAlvo(Ped pessoa)
        {
            float distancia = Game.Player.Character.Position.DistanceTo(pessoa.Position);
            string quem = QuemEPessoa(pessoa);
            if (pessoa.IsInVehicle())
                quem = Texto.De("{0} no veículo", quem);
            string morte = pessoa.IsDead ? ", " + Texto.De("sem vida") : "";
            return quem + morte + ", " + TextoDeDistancia.Metros(distancia);
        }
    }
}

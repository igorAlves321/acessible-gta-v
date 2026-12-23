using GTA;

namespace GtaAcessivel
{
    /// <summary>Ajuda de mira: diz quem está na mira e, se o jogador quiser, prende a mira num inimigo (ou em quem a missão marcou de vermelho).</summary>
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
        private int _veiculoDaCameraPropria;

        private void TickMira()
        {
            TirarAmigoDaMiraDoJogo();
            SegurarMira();
            SegurarBotaoDeMirar();

            Ped naMira = PessoaNaMira() ?? PessoaNaMiraDoPiloto();
            NaoAtirarEmAmigo(naMira);

            if (!_leituraDaMira.Passou(Game.GameTime))
                return;

            GuiarMiraTeimosa(naMira);
            AnotarMiraSemPrender(naMira);

            // Alvo fora do raio da varredura (tiro de longe) também precisa do som de acerto.
            if (naMira != null)
                _retornoDeTiro.Acompanhar(naMira, Game.Player.Character, Game.GameTime);

            if (_config.Combate.FalarNaMira)
                FalarDaMira(naMira);
        }

        private void SegurarMira()
        {
            if (!PodePrenderMira())
            {
                SoltarAsMiras();
                return;
            }

            if (AlvoDaMiraAtual != AlvoDaMira.Pessoas)
            {
                _miraPresa.Soltar();
                SegurarMiraEmCoisa();
                return;
            }

            // Com a mira já no veículo ou objeto da missão, ela não pula pra uma pessoa que aparece.
            if (_miraEmCoisa.Alvo == null)
                SegurarMiraEmPessoa();

            // O resto responde a quem apertou o botão procurando o alvo. Aqui foi o mod.
            if ((!BotaoApertado(Control.Aim) || IndoPraPosicaoDeTiro) && PilotoCuidaDaMira())
            {
                _miraEmCoisa.Soltar();
                return;
            }

            if (SegurouCoisaDaMissao())
                return;

            DizerOndeEstaOAlvoDaMissao(Game.GameTime);
            LembrarDosVeiculos(Game.GameTime);
        }

        private void SegurarMiraEmPessoa()
        {
            switch (_miraPresa.Atualizar(Game.Player.Character, AlvosDaMiraEmPessoas(), VemPrimeiroNaMira,
                LinhaDeTiroLivre, TemAmigoColado, PilotoCuidaDaMira(), Game.GameTime))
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

            if (_miraPresa.Alvo != null && !_miraPresa.SoACabeca && _config.Combate.TrocarParteDoCorpo)
                TrocarParteDaMira();
        }

        /// <summary>Puxão pra esquerda sobe pelo corpo do alvo, pra direita desce.</summary>
        private void TrocarParteDaMira()
        {
            int sentido = _puxaoDaCamera.Ler(Game.GameTime);
            if (sentido == 0)
                return;

            string texto;
            if (_miraPresa.TrocarParte(sentido, Game.Player.Character))
            {
                SonsDoCombate.ParteDoCorpo(_miraPresa.ParteEscolhida.Altura, Numeros.Limitar01(_config.Combate.Volume));
                texto = DescreverParteMirada();
            }
            else
            {
                texto = Texto.De("Não vejo o alvo agora. A parte não mudou.");
            }

            // Foi o jogador que pediu: corta o que estiver sendo lido, como uma tecla.
            Fala.ResponderTecla(() => Fala.Pedir(texto));
        }

        /// <summary>"Cabeça." ou, com ela escondida, "Cabeça, atrás de um veículo. Mirando: peito."</summary>
        private string DescreverParteMirada()
        {
            if (_miraPresa.SoACabeca)
                return Texto.De("Na cabeça, tem um amigo colado nele.");

            string escolhida = Texto.De(_miraPresa.ParteEscolhida.Nome);
            if (!_miraPresa.EscolhidaEscondida)
                return escolhida + ".";

            return Texto.De("{0}, atrás de um veículo.", escolhida) + " "
                + Texto.De("Mirando: {0}.", Texto.De(_miraPresa.ParteMirada.Nome));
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

            // Mirando no peito, como sempre foi, a parte não precisa ser dita.
            bool noPeitoNormal = !_miraPresa.EscolhidaEscondida && !_miraPresa.SoACabeca
                && _miraPresa.ParteEscolhida == ParteDoCorpo.Todas[ParteDoCorpo.Peito];
            string onde = noPeitoNormal ? "" : " " + DescreverParteMirada();
            Fala.Pedir(Texto.De("Mira presa. {0}.", DescreverAlvo(alvo)) + onde);
        }

        private bool PodePrenderMira()
        {
            if (!InimigosEmDia)
                return false;

            Ped eu = Game.Player.Character;
            if (PilotoCuidaDaMira())
                return ArmaDaMiraPresa(eu);
            if (!MiraPresaVale)
                return false;

            return eu.IsInVehicle() ? PodePrenderDeDentro(eu) : PodePrenderAPe(eu);
        }

        private bool PodePrenderAPe(Ped eu)
        {
            // Algumas cenas de missão põem o jogador mirando e desligam o botão, ou tratam a mira elas mesmas.
            bool mirando = TravaNaMissao
                ? Game.Player.IsAiming || (BotaoApertado(Control.Aim) && (PessoaNaMira() != null || _quemFazRefem.Count > 0))
                : Game.IsControlPressed(Control.Aim) && Game.Player.IsAiming;
            return mirando && ArmaDaMiraPresa(eu);
        }

        /// <summary>O lança-mísseis teleguiado tem a trava dele.</summary>
        private static bool ArmaDaMiraPresa(Ped eu)
        {
            Weapon arma = eu.Weapons.Current;
            return Armas.EhDeFogo(arma) && arma.Hash != WeaponHash.HomingLauncher;
        }

        private bool PodePrenderDeDentro(Ped eu)
        {
            if (!_config.Combate.PrenderMiraNoVeiculo)
                return false;

            SituacaoDaMiraDeDentro situacao = MiraDeDentro.Situacao(eu);
            AvisarCameraPropria(situacao == SituacaoDaMiraDeDentro.CameraPropria, eu.CurrentVehicle);
            return situacao == SituacaoDaMiraDeDentro.Mira;
        }

        /// <summary>Uma vez por veículo: repetir a cada mirada vira barulho.</summary>
        private void AvisarCameraPropria(bool cameraPropria, Vehicle veiculo)
        {
            if (!cameraPropria || veiculo == null || veiculo.Handle == _veiculoDaCameraPropria)
                return;

            _veiculoDaCameraPropria = veiculo.Handle;
            Fala.Pedir(Texto.De("Esta arma usa uma câmera própria. A mira presa não funciona nela."));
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
                    string lado = EhAmigoDaMissao(naMira) ? Texto.De("Amigo.") + " "
                        : InimigosVivos().Contains(naMira) ? Texto.De("Inimigo.") + " " : "";
                    Fala.Pedir(lado + DescreverAlvo(naMira) + ".");
                    break;
                case AvisoDaMira.AlvoMorreu:
                    // No tiroteio a próxima mira vem logo: ela espera o jogador saber que acertou.
                    Fala.Pedir(Texto.De("Alvo morto."), PrioridadeDaFala.Importante);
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

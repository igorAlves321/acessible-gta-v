using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Com o piloto a pé ligado, ele se protege na luta. Parado, vai pra proteção mais perto
    /// assim que tem inimigo. Andando, só quando está apanhando: aí larga o caminho, encosta,
    /// e segue quando o perigo passa ou depois de um tempo, porque em muita missão a polícia
    /// não para de chegar e quem fica parado não termina.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Com menos vida que isso, levando tiro, vale largar o caminho.</summary>
        private const float VidaPraLargarOCaminho = 0.85f;

        private const int FeridoHaPoucoMs = 5000;
        private const int EsperaPraSeProtegerMs = 700;
        private const int NaProtecaoNoMaximoMs = 15000;
        private const int CaminhoLivreMs = 2000;

        // Entre uma proteção e a próxima. Andando é mais, pra ele avançar de verdade.
        private const int EntreProtecoesParadoMs = 8000;
        private const int EntreProtecoesAndandoMs = 10000;

        /// <summary>Dali já dá pra encostar sem andar.</summary>
        private const float ColadoNaProtecaoM = 1.5f;

        private PilotoAteAProtecao _ateAProtecao;
        private readonly Persistencia _querProtecao = new Persistencia();
        private readonly Persistencia _caminhoLivre = new Persistencia();
        private Vector3 _protecaoDaLuta;
        private int _protecaoLiberadaEm;
        private int _naProtecaoDesde;

        /// <summary>O piloto largou o caminho pra se proteger, e volta a andar depois.</summary>
        private bool _seguirDepoisDaProtecao;

        /// <summary>Foi o piloto que encostou o jogador, e ele continua lá.</summary>
        private bool _protegidoPeloPiloto;

        private bool IndoPraProtecao => _jeitoDoPiloto is PilotoAteAProtecao;

        /// <summary>A busca de proteção tem que rodar mesmo com o aviso falado desligado.</summary>
        private bool PilotoUsaProtecao => _config.Combate.ProtegerNoPiloto && (_jeitoDoPiloto is PilotoAPe || PilotoNaEspera);

        private void TickProtecaoDoPiloto()
        {
            VerSeSaiuDaProtecao();
            if (_seguirDepoisDaProtecao && !IndoPraProtecao)
            {
                VerSeSegueCaminho();
                return;
            }

            if (_querProtecao.Durou(PrecisaDeProtecao(), Game.GameTime, _pilotoLigado ? 0 : EsperaPraSeProtegerMs))
            {
                _querProtecao.Zerar();
                IrPraProtecao();
            }
        }

        /// <summary>Mexer pra andar na proteção é assumir o controle: sem isso, o piloto puxaria o jogador de volta.</summary>
        private void VerSeSaiuDaProtecao()
        {
            if (!_protegidoPeloPiloto)
                return;

            bool encostando = _passoDaProtecao != PassoDaProtecao.Nenhum;
            if (_pilotoLigado || (!encostando && !Game.Player.Character.IsInCover))
            {
                _protegidoPeloPiloto = false;
                return;
            }

            if (ControlesDoJogador.MexeuPraAndar() && !MenuDePausaAberto && !MomentoDoJogo.JogoNoControle)
                SoltarPilotoNaProtecao();
        }

        private bool PrecisaDeProtecao()
        {
            int agora = Game.GameTime;
            bool achou = _achouCobertura && _coberturaLidaEm != 0 && agora - _coberturaLidaEm <= ValidadeDaCoberturaMs;
            // Com o alvo fugindo, parar pra se proteger é perder a missão.
            if (!achou || !PilotoUsaProtecao || _alvoFugindo || IndoPraProtecao || agora < _protecaoLiberadaEm
                || _passoDaProtecao != PassoDaProtecao.Nenhum || _objetivoEhProteger || FaltaPegarArma() || ProtecaoSemVista(_cobertura)
                || MenuDePausaAberto || MomentoDoJogo.JogoNoControle)
                return false;

            Ped eu = Game.Player.Character;
            if (eu.IsDead || Furtivo(eu) || !PodeProcurarCobertura(InimigosVivos()))
                return false;

            // Parado, o jogador que mexe o analógico quer ir pra outro lugar. Ferido já é urgente: não espera.
            return _pilotoLigado ? PilotoFerido() : !ControlesDoJogador.MexeuPraAndar();
        }

        /// <summary>O piloto está andando, levou tiro agora há pouco e a vida está baixa.</summary>
        private bool PilotoFerido() =>
            _jeitoDoPiloto is PilotoAPe && !IndoPraProtecao && !IndoPraPosicaoDeTiro && PilotoUsaProtecao
            && Game.GameTime - _feridoEm < FeridoHaPoucoMs
            && Pessoas.FracaoDaVida(Game.Player.Character) < VidaPraLargarOCaminho;

        private void IrPraProtecao()
        {
            _seguirDepoisDaProtecao = _pilotoLigado;
            _protecaoLiberadaEm = Game.GameTime + (_pilotoLigado ? EntreProtecoesAndandoMs : EntreProtecoesParadoMs);
            _protecaoDaLuta = _cobertura;
            Log.Info($"Proteção: o piloto se protege, andando={_pilotoLigado}.");

            Ped eu = Game.Player.Character;
            if (Geometria.Distancia2D(eu.Position, _protecaoDaLuta) <= ColadoNaProtecaoM)
            {
                PararPilotoCalado();
                EncostarNaLuta();
                return;
            }

            _ateAProtecao = _ateAProtecao ?? new PilotoAteAProtecao(CriarCombateDoPiloto(), MissaoTemPressa);
            LigarPilotoCom(_ateAProtecao, eu, null, _protecaoDaLuta);
            if (!IndoPraProtecao)
                _seguirDepoisDaProtecao = false;
        }

        /// <summary>Solta o piloto sem dizer que o jogador está no controle: ele continua logo depois.</summary>
        private void PararPilotoCalado()
        {
            JeitoDeIr jeito = _jeitoDoPiloto;
            _jeitoDoPiloto = null;
            _pilotoDestino = null;
            jeito?.Encerrar();
        }

        private void EncostarNaLuta()
        {
            _naProtecaoDesde = Game.GameTime;
            _caminhoLivre.Zerar();
            _protegidoPeloPiloto = true;
            Encostar(_protecaoDaLuta, MotivoDaProtecao.Luta);
        }

        /// <summary>O piloto parou perto da proteção: encosta. Longe, não achou caminho, e segue como antes.</summary>
        private void ChegouNaProtecao()
        {
            if (Geometria.Distancia2D(Game.Player.Character.Position, _protecaoDaLuta) <= PertoDaProtecaoM)
                EncostarNaLuta();
        }

        private void VerSeSegueCaminho()
        {
            // Um objetivo novo já pôs o piloto pra andar.
            if (_pilotoLigado || Game.Player.Character.IsDead)
            {
                _seguirDepoisDaProtecao = false;
                return;
            }

            if (MomentoDoJogo.JogoNoControle || MenuDePausaAberto)
                return;

            if (_passoDaProtecao != PassoDaProtecao.Nenhum)
                return;

            int agora = Game.GameTime;
            bool livre = _caminhoLivre.Durou(InimigosEmDia && InimigosVivos().Count == 0, agora, CaminhoLivreMs);
            bool protegido = Game.Player.Character.IsInCover;
            if (protegido && !livre && agora - _naProtecaoDesde < NaProtecaoNoMaximoMs)
                return;

            _seguirDepoisDaProtecao = false;
            _protecaoLiberadaEm = agora + EntreProtecoesAndandoMs;
            RetomarCaminho();
        }

        private void RetomarCaminho()
        {
            if (ObjetivoEhMirar())
                return;

            SeguirObjetivoSePreciso();
            if (LerDestino() != null)
                LigarPiloto();
        }

        /// <summary>O jogador assumiu o controle com o piloto esperando na proteção.</summary>
        private void SoltarPilotoNaProtecao()
        {
            _seguirDepoisDaProtecao = _protegidoPeloPiloto = _seguraPosicao = false;
            _pilotoEsperaObjetivo = false;
            Fala.Pedir(Texto.De("Piloto desligado. Você está no controle."));
        }
    }
}

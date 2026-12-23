using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Audiodescrição escrita das cenas: quando toca uma cena que tem roteiro no
    /// arquivo do idioma (scripts\GtaAcessivel\cenas\pt.json), fala o que acontece
    /// na imagem, trecho por trecho, no segundo certo da cena e na primeira pausa
    /// das falas dos personagens. Com roteiro, a descrição pelos dados do jogo fica
    /// quieta, pra não dizer a mesma cena duas vezes. Com a voz gravada escolhida,
    /// o trecho que tem gravação (cenas\audio\pt\&lt;id&gt;.mp3) toca ela; o que não tem
    /// sai pelo leitor de tela. Enquanto um trecho é falado, a cena espera
    /// (AudiodescricaoEspera.cs). Toda cena, com roteiro ou não, deixa no log os
    /// tempos dela, pra acertar o arquivo depois.
    /// </summary>
    public partial class ModPrincipal
    {
        // Uma fala de personagem dura uns 2 segundos: olhar a cada 100 ms pega o começo de cada uma.
        private const int IntervaloDaAudiodescricaoMs = 100;

        // O jogo pode demorar um pouco pra dizer qual cena carregou: tenta por este tempo.
        private const int JanelaDeReconhecerMs = 1000;

        // Uma pausa assim entre as falas já cabe um trecho sem atropelar ninguém.
        private const int PausaParaDescreverMs = 300;

        // Se as falas não param, o trecho sai assim mesmo: a última fala dá pra repetir
        // com a tecla, mas a imagem que passou sem descrição não volta.
        private const int EsperaMaximaPelaPausaMs = 4000;

        private readonly Intervalo _olharAudiodescricao = new Intervalo(IntervaloDaAudiodescricaoMs);
        private readonly Persistencia _pausaDasFalas = new Persistencia();
        private readonly DiarioDaCena _diarioDaCena = new DiarioDaCena();
        private Dictionary<string, RoteiroDaCena> _roteiros;
        private string _idiomaDosRoteiros;
        private bool _cenaEmAndamento;
        private bool _cenaReconhecida;
        private RoteiroDaCena _roteiroAtual;
        private int _proximoTrecho;
        private bool _avisouRoteirosComProblema;
        private bool _avisouVozGravadaComProblema;

        /// <summary>A cena tocando tem audiodescrição escrita, e ela está ligada.</summary>
        private bool CenaTemAudiodescricao => _roteiroAtual != null;

        private void TickAudiodescricao()
        {
            if (!CenaDoJogo.Tocando)
            {
                EncerrarCena();
                return;
            }

            if (MenuDePausaAberto)
            {
                SoltarCena();
                VozGravada.Pausar();
                return;
            }

            VozGravada.Continuar();
            TickEsperaDaCena();
            if (!_olharAudiodescricao.Passou(Relogio.Agora))
                return;

            int tempo = CenaDoJogo.Tempo;
            if (!_cenaEmAndamento)
                ComecarCena();
            if (!_cenaReconhecida)
                ReconhecerCena(tempo);
            if (!_cenaReconhecida)
                return;

            bool legendaNaTela = Function.Call<bool>(Hash.IS_MESSAGE_BEING_DISPLAYED);
            int parte = CenaDoJogo.Parte;
            _diarioDaCena.Acompanhar(tempo, legendaNaTela, parte);

            if (_roteiroAtual != null)
                DescreverTrechoDaVez(tempo, legendaNaTela, parte);
        }

        private void ComecarCena()
        {
            _cenaEmAndamento = true;
            _cenaReconhecida = false;
            _roteiroAtual = null;
            _proximoTrecho = 0;
            _pausaDasFalas.Zerar();
            CarregarRoteirosSePreciso();
        }

        private void ReconhecerCena(int tempo)
        {
            string nome = CenaDoJogo.QualDestas(_roteiros.Keys);
            if (nome == null && tempo < JanelaDeReconhecerMs)
                return;

            _cenaReconhecida = true;
            RoteiroDaCena roteiro = nome == null ? null : _roteiros[nome];
            if (Legendas.Audiodescrever && roteiro != null && roteiro.Trechos.Count > 0)
            {
                _roteiroAtual = roteiro;
                _proximoTrecho = TrechosQueJaPassaram(roteiro, tempo);
            }

            // Sem roteiro, procura o nome pelos jeitos que o jogo dá nome às cenas, só pro log.
            string nomeProvavel = nome ?? CenaDoJogo.QualDestas(NomesProvaveis.Montar(_roteiros.Keys));
            _diarioDaCena.Comecou(nome ?? nomeProvavel, roteiro?.Trechos.Count ?? 0, CenaDoJogo.Duracao);
        }

        /// <summary>Com o mod carregado no meio da cena, os trechos do que já passou não podem sair em fila.</summary>
        private static int TrechosQueJaPassaram(RoteiroDaCena roteiro, int tempo) =>
            roteiro.Trechos.TakeWhile(trecho => tempo - trecho.Milissegundo > EsperaMaximaPelaPausaMs).Count();

        private void DescreverTrechoDaVez(int tempo, bool legendaNaTela, int parte)
        {
            if (_proximoTrecho >= _roteiroAtual.Trechos.Count)
                return;

            TrechoDaCena trecho = _roteiroAtual.Trechos[_proximoTrecho];
            if (tempo < trecho.Milissegundo || (trecho.Parte.HasValue && parte < trecho.Parte.Value))
                return;

            bool emPausa = !legendaNaTela && !Fala.Ocupada && !VozGravada.Tocando;
            bool pausaBasta = _pausaDasFalas.Durou(emPausa, Relogio.Agora, PausaParaDescreverMs);
            if (!pausaBasta && tempo - trecho.Milissegundo < EsperaMaximaPelaPausaMs)
                return;

            bool gravada = TocarVozGravada(trecho);
            if (!gravada)
            {
                // Importante: a fala de personagem que vier logo depois espera o trecho acabar.
                Fala.Pedir(trecho.Texto, PrioridadeDaFala.Importante);
            }

            TrechoComecou(gravada);
            _diarioDaCena.Falou(_proximoTrecho, trecho, tempo, gravada);
            _proximoTrecho++;
            _pausaDasFalas.Zerar();
        }

        /// <summary>Toca a gravação do trecho, se a voz gravada foi escolhida e ela existe. False: fala pelo leitor.</summary>
        private bool TocarVozGravada(TrechoDaCena trecho)
        {
            if (Legendas.VozDaAudiodescricao != VozDaAudiodescricao.Gravada)
                return false;

            string arquivo = RoteirosDasCenas.VozGravadaDo(Caminhos.PastaDoMod, _idiomaDosRoteiros, trecho);
            if (arquivo == null)
                return false;

            if (VozGravada.Tocar(arquivo))
                return true;

            // O texto sai pelo leitor; o aviso é uma vez só, pra não repetir a cada trecho.
            if (!_avisouVozGravadaComProblema)
            {
                _avisouVozGravadaComProblema = true;
                Fala.Pedir(Texto.De("A voz gravada da audiodescrição não tocou. Vou usar o leitor de tela. O log diz o motivo."), PrioridadeDaFala.Critica);
            }

            return false;
        }

        private void EncerrarCena()
        {
            if (!_cenaEmAndamento)
                return;

            // Cena pulada ou cortada: a descrição dela não pode continuar por cima do jogo.
            VozGravada.Parar();
            SoltarCena();
            _trechoNoAr = TrechoNoAr.Nenhum;

            int naoFalados = _roteiroAtual == null ? 0 : _roteiroAtual.Trechos.Count - _proximoTrecho;
            _diarioDaCena.Acabou(naoFalados);
            _cenaEmAndamento = false;
            _roteiroAtual = null;
        }

        /// <summary>Lê o arquivo do idioma em uso na primeira cena, e de novo se o idioma mudou.</summary>
        private void CarregarRoteirosSePreciso()
        {
            if (_roteiros != null && _idiomaDosRoteiros == Idioma.Atual)
                return;

            _idiomaDosRoteiros = Idioma.Atual;
            string arquivo = "cenas\\" + Idioma.Atual + ".json";
            try
            {
                _roteiros = RoteirosDasCenas.Ler(RoteirosDasCenas.CaminhoDo(Caminhos.PastaDoMod, Idioma.Atual));
                Log.Info("Audiodescrição: " + _roteiros.Count + " cenas com roteiro em " + arquivo + ".");

                // O português vem com o mod: sem ele, a instalação está faltando arquivo.
                if (_roteiros.Count == 0 && Idioma.Atual == Idioma.Portugues)
                    AvisarRoteirosComProblema("Audiodescrição: " + arquivo + " não foi achado ou está vazio. Instale o mod de novo.", null);
            }
            catch (Exception ex)
            {
                _roteiros = new Dictionary<string, RoteiroDaCena>(StringComparer.OrdinalIgnoreCase);
                AvisarRoteirosComProblema("Audiodescrição: não deu pra ler " + arquivo + ".", ex);
            }
        }

        private void AvisarRoteirosComProblema(string mensagem, Exception ex)
        {
            Log.Erro(mensagem, ex);
            if (_avisouRoteirosComProblema)
                return;

            _avisouRoteirosComProblema = true;
            Fala.Pedir(Texto.De("Não deu pra ler a audiodescrição das cenas. O log diz o motivo."), PrioridadeDaFala.Critica);
        }
    }
}

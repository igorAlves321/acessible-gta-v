using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Leitor do celular do jogo (iFruit, Badger e Facade).
    ///
    /// O que é dito:
    /// - Pegar e guardar o celular.
    /// - O nome do app que abriu (Contatos, Mensagens, E-mail...), descoberto
    ///   pelo script do jogo que está rodando.
    /// - O nome da linha focada (app, contato, mensagem, ajuste), e o texto da
    ///   mensagem ou do e-mail que abriu. O jogo entrega só o número da linha;
    ///   quem sabe o nome é a ListaDoCelular de cada tela. Sem nome certo, o mod
    ///   fala o número e não chuta.
    /// - A chamada e as opções dela, no LeitorDeChamada.cs.
    ///
    /// Desliga junto com o leitor de menu (LeitorDeMenuECelular na configuração).
    /// </summary>
    public partial class ModPrincipal
    {
        // Script do jogo que roda enquanto o celular está na mão.
        private const string ScriptDoCelularNaMao = "cellphone_flashhand";

        // Scripts dos apps do celular no modo história e o nome que o mod fala.
        private static readonly string[,] AppsDoCelular =
        {
            { "appcontacts", "Contatos" },
            { "apptextmessage", "Mensagens" },
            { "appemail", "E-mail" },
            { "appinternet", "Internet" },
            { "appcamera", "Câmera" },
            { "appsettings", "Configurações do celular" },
            { "appchecklist", "Checklist" },
            { "apptrackify", "Trackify" },
            { "appzit", "ZiT" },
        };

        private const string ScriptDeMensagens = "apptextmessage";
        private const string ScriptDeEmail = "appemail";

        // Telas sem lista: o número da linha ali é resto da tela anterior.
        private static readonly string[] AppsSemLista = { "appinternet", "appcamera", "apptrackify", "appzit" };

        // O do prólogo é um aparelho antigo, que não é de nenhum dos três.
        private static readonly string[] TelasDeCelular =
        {
            "cellphone_prologue",
            "cellphone_ifruit",
            "cellphone_badger",
            "cellphone_facade",
        };

        // Curto, pra já saber a linha certa quando o Enter vem logo depois da seta.
        private const int IntervaloDaSelecaoMs = 50;
        private const int TempoMaximoDaRespostaMs = 1000;

        // Algumas perguntas sem resposta são normais na troca de tela; tantas seguidas, o celular parou.
        private const int RespostasPerdidasAteDesistir = 5;
        private const int EsperaDepoisDeRespostaPerdidaMs = 500;
        private const int EsperaDepoisDeTrocarDeTelaMs = 400;

        private enum EtapaDaSelecao { Parada, CarregandoTela, ProntaPraPedir, EsperandoResposta, Desistiu }

        private int _hashDoCelularNaMao;
        private int[] _hashesDosApps;

        private bool _celularAberto;
        private string _telaDoCelular;        // nome do filme scaleform da marca
        private Scaleform _filmeDoCelular;
        private int _filmePedidoEm;

        private EtapaDaSelecao _etapaDaSelecao = EtapaDaSelecao.Parada;
        private int _respostaDaSelecao;
        private int _selecaoPedidaEm;
        private int _proximaSelecaoEm;
        private int _respostasPerdidas;

        private readonly Intervalo _checagemDosApps = new Intervalo(250);
        private int _appAberto = -1;          // índice em AppsDoCelular, -1 = tela inicial

        private int _linhaDoCelular = int.MinValue;
        private int _linhaFalada = int.MinValue;
        private int _ignorarLinhaAte;
        private string _introducaoDaLinha;    // dito antes da próxima linha: "Tela inicial. Contatos"

        private TelaInicialDoCelular _telaInicial;
        private Dictionary<string, ListaDoCelular> _listasDosApps;
        private EstadoDoCelular _estadoDoCelular;
        private int _linhaDeFora;             // a linha que abriu a tela de agora
        private bool _textoAberto;            // a linha abriu num texto, e não numa lista
        private bool _avisouQueNaoLeONome;

        private void TickLeitorDeCelular()
        {
            if (!LeitorDeMenuLigado)
            {
                if (_celularAberto)
                    FecharEstadoDoCelular();
                return;
            }

            try
            {
                AtualizarLeitorDeCelular();
            }
            catch (Exception ex)
            {
                RegistrarErroDoLeitorDeMenu(ex);
            }
        }

        private void AtualizarLeitorDeCelular()
        {
            if (_hashesDosApps == null)
            {
                _hashDoCelularNaMao = Game.GenerateHash(ScriptDoCelularNaMao);
                _hashesDosApps = new int[AppsDoCelular.GetLength(0)];
                for (int i = 0; i < _hashesDosApps.Length; i++)
                    _hashesDosApps[i] = Game.GenerateHash(AppsDoCelular[i, 0]);
                CriarListasDoCelular();
            }

            int agora = Game.GameTime;
            bool aberto = ScriptRodando(_hashDoCelularNaMao);

            // Com o menu de pausa aberto, quem fala é o menu.
            bool podeFalar = !_menuVisto;

            if (aberto && !_celularAberto)
            {
                AbrirEstadoDoCelular(agora);
                if (podeFalar)
                    Fala.Pedir(Texto.De("Celular"));
            }
            else if (!aberto && _celularAberto)
            {
                FecharEstadoDoCelular();
                if (podeFalar)
                    Fala.Pedir(Texto.De("Celular guardado"));
                return;
            }

            if (!_celularAberto)
                return;

            // A linha muda antes da checagem de rotina perceber o app novo. Sem conferir
            // de novo, a primeira linha dos contatos sairia como o primeiro app.
            int linhaAntes = _linhaDoCelular;
            AtualizarSelecaoDoCelular(agora);
            bool linhaMudou = _linhaDoCelular != linhaAntes;

            AtualizarChamada(agora, podeFalar);
            if (ChamadaSemLista)
                return;

            // Na chamada, o app que ficou por baixo não aparece.
            if (_chamada == SituacaoDaChamada.SemChamada)
            {
                if (_checagemDosApps.Passou(agora) || linhaMudou)
                    ChecarAppAberto(agora, podeFalar);

                ChecarLinhaAberta(agora, podeFalar);
                if (_textoAberto || TelaSemLista())
                    return;
            }

            // Depois de trocar de tela, o número da opção ainda é o da tela
            // anterior por alguns instantes. Espera antes de ler.
            if (agora < _ignorarLinhaAte || _linhaDoCelular == int.MinValue)
                return;

            if (_linhaDoCelular == _linhaFalada || Guardando())
                return;

            _linhaFalada = _linhaDoCelular;
            string texto = NomeDaLinha(_linhaDoCelular) ?? Texto.De("Item {0}", _linhaDoCelular + 1);
            if (_introducaoDaLinha != null)
            {
                texto = Frase.ComPonto(_introducaoDaLinha) + " " + texto;
                _introducaoDaLinha = null;
            }

            if (podeFalar)
                Fala.ResponderTecla(() => Fala.Pedir(texto));
        }

        /// <summary>Ao desligar uma chamada, a tela inicial passa rápido, já com o celular indo pro bolso.</summary>
        private static bool Guardando() =>
            MemoriaDoCelular.VersaoConhecidaDoJogo && MemoriaDoCelular.Estado == EstadoDoCelular.Guardando;

        private void CriarListasDoCelular()
        {
            _telaInicial = new TelaInicialDoCelular();
            _listasDosApps = new Dictionary<string, ListaDoCelular>
            {
                ["appcontacts"] = new ContatosDoCelular(),
                [ScriptDeMensagens] = new MensagensDoCelular(),
                [ScriptDeEmail] = new EmailsDoCelular(),
                ["appsettings"] = new AjustesDoCelular(),
                ["appchecklist"] = new ChecklistDoCelular(),
            };
        }

        private bool TelaSemLista() =>
            _appAberto >= 0 && Array.IndexOf(AppsSemLista, AppsDoCelular[_appAberto, 0]) >= 0;

        /// <summary>A lista da tela de agora, ou null se o mod não sabe ler os nomes dela.</summary>
        private ListaDoCelular ListaAberta()
        {
            ListaDoCelular lista = _telaInicial;
            if (_appAberto >= 0)
                _listasDosApps.TryGetValue(AppsDoCelular[_appAberto, 0], out lista);
            if (lista == null)
                return null;

            if (MemoriaDoCelular.VersaoConhecidaDoJogo && MemoriaDoCelular.DonoConhecido && lista.DaPraLer)
                return lista;

            AvisarQueNaoLeNomes(lista);
            return null;
        }

        private void AvisarQueNaoLeNomes(ListaDoCelular lista)
        {
            if (_avisouQueNaoLeONome)
                return;

            _avisouQueNaoLeONome = true;
            Log.Erro("Leitor de celular: sem os nomes de " + lista.GetType().Name
                + " na versão " + MemoriaDoJogo.Versao + " do jogo.");
            Fala.Pedir(Texto.De("Nesta versão do jogo, só consigo dizer o número dos itens do celular."), PrioridadeDaFala.Critica);
        }

        private string NomeDaLinha(int linha)
        {
            if (_chamada == SituacaoDaChamada.EscolhendoServico)
                return ChamadaDoCelular.Servico(linha);

            ListaDoCelular lista = ListaAberta();
            return DentroDaLinha() ? lista?.LinhaDeDentro(_linhaDeFora, linha) : lista?.Linha(linha);
        }

        /// <summary>O e-mail usa esse estado o tempo todo, então nele não quer dizer nada.</summary>
        private bool DentroDaLinha() => _estadoDoCelular == EstadoDoCelular.DentroDaLinha && !NoEmail();

        private bool NoEmail() => _appAberto >= 0 && AppsDoCelular[_appAberto, 0] == ScriptDeEmail;

        private bool AbreSemMudarDeEstado() => NoEmail() || ListaAberta()?.AbreSemMudarDeEstado == true;

        /// <summary>Percebe quando o jogador abriu a linha focada, ou voltou dela pra lista.</summary>
        private void ChecarLinhaAberta(int agora, bool podeFalar)
        {
            if (_appAberto < 0)
                return;

            bool estavaDentro = DentroDaLinha();
            if (MemoriaDoCelular.VersaoConhecidaDoJogo)
                _estadoDoCelular = MemoriaDoCelular.Estado;

            string conteudo = null;
            bool mudou = DentroDaLinha() != estavaDentro;
            if (mudou)
            {
                _textoAberto = false;
                if (!estavaDentro)
                {
                    _linhaDeFora = Math.Max(0, _linhaDoCelular);
                    ListaDoCelular lista = ListaAberta();
                    lista?.AoAbrirLinha();
                    conteudo = lista?.Conteudo(_linhaDeFora);
                    _textoAberto = conteudo != null;
                }
            }
            else if (podeFalar && (estavaDentro || AbreSemMudarDeEstado()))
            {
                mudou = ChecarTextoAberto(out conteudo);
            }

            if (!mudou)
                return;

            if (podeFalar && conteudo != null)
                Fala.ResponderTecla(() => Fala.Pedir(conteudo));
            EsquecerLinhaDoCelular();
            _ignorarLinhaAte = agora + EsperaDepoisDeTrocarDeTelaMs;
        }

        /// <summary>
        /// O jogo não diz quando um e-mail, um assunto da checklist ou outro menu do
        /// contato está aberto, então quem conta são as teclas do celular. True se a
        /// tela mudou.
        /// </summary>
        private bool ChecarTextoAberto(out string conteudo)
        {
            conteudo = null;
            if (_textoAberto)
            {
                _textoAberto = !ApertouNoCelular(Control.PhoneCancel);
                return !_textoAberto;
            }

            if (_linhaDoCelular < 0 || !ApertouNoCelular(Control.PhoneSelect))
                return false;

            ListaDoCelular lista = ListaAberta();
            string menuNovo = DentroDaLinha() ? lista?.TrocarMenuDeDentro(_linhaDoCelular) : null;
            if (menuNovo != null)
            {
                _introducaoDaLinha = menuNovo;
                return true;
            }

            conteudo = DentroDaLinha()
                ? lista?.ConteudoDeDentro(_linhaDeFora, _linhaDoCelular)
                : lista?.Conteudo(_linhaDoCelular);
            _textoAberto = conteudo != null;
            return _textoAberto;
        }

        private static bool ApertouNoCelular(Control controle) =>
            Game.IsControlJustPressed(controle) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, (int)controle);

        private void AbrirEstadoDoCelular(int agora)
        {
            _celularAberto = true;
            _appAberto = -1;
            EsquecerAppAberto();
            _introducaoDaLinha = null;
            _respostasPerdidas = 0;
            _ignorarLinhaAte = agora + EsperaDepoisDeTrocarDeTelaMs;

            _telaDoCelular = TelaEmUso();
            _filmePedidoEm = agora;
            _etapaDaSelecao = EtapaDaSelecao.CarregandoTela;
            PedirTelaEmUso();

            Log.Info("Leitor de celular: aberto, tela " + (_telaDoCelular ?? "ainda não carregada") + ".");
        }

        /// <summary>
        /// Só pega a tela que o jogo já carregou. Pedir outra criaria um celular que
        /// ninguém vê, e as respostas viriam dele (no prólogo era o que acontecia).
        /// </summary>
        private void PedirTelaEmUso()
        {
            if (_telaDoCelular != null)
                _filmeDoCelular = new Scaleform(_telaDoCelular);
        }

        private static string TelaEmUso()
        {
            string doPersonagem = TelaDoCelularDoPersonagem();
            if (TelaCarregada(doPersonagem))
                return doPersonagem;

            return Array.Find(TelasDeCelular, TelaCarregada);
        }

        private static bool TelaCarregada(string tela) =>
            Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_FILENAME_LOADED, tela);

        /// <summary>Devolve só o pedido do mod. O celular do jogo continua com o dele.</summary>
        private void SoltarTelaDoCelular()
        {
            _filmeDoCelular?.Dispose();
            _filmeDoCelular = null;
        }

        private void FecharEstadoDoCelular()
        {
            _celularAberto = false;
            _appAberto = -1;
            EsquecerAppAberto();
            _respostaDaSelecao = 0;
            _etapaDaSelecao = EtapaDaSelecao.Parada;
            SoltarTelaDoCelular();
            Log.Info("Leitor de celular: fechado.");
        }

        private void EsquecerAppAberto()
        {
            EsquecerLinhaDoCelular();
            _textoAberto = false;
            _chamada = SituacaoDaChamada.SemChamada;
            _estadoDoCelular = EstadoDoCelular.NaLista;
        }

        private void EsquecerLinhaDoCelular()
        {
            _linhaDoCelular = int.MinValue;
            _linhaFalada = int.MinValue;
        }

        private void ChecarAppAberto(int agora, bool podeFalar)
        {
            int app = -1;
            for (int i = 0; i < _hashesDosApps.Length; i++)
            {
                if (ScriptRodando(_hashesDosApps[i]))
                {
                    app = i;
                    break;
                }
            }

            if (app == _appAberto)
                return;

            int anterior = _appAberto;
            _appAberto = app;

            // A opção lida até agora era da tela anterior: descarta e espera a nova.
            EsquecerAppAberto();
            _ignorarLinhaAte = agora + EsperaDepoisDeTrocarDeTelaMs;

            if (app >= 0)
            {
                _introducaoDaLinha = null;
                Log.Info("Leitor de celular: app " + AppsDoCelular[app, 0] + ".");
                if (podeFalar)
                    Fala.Pedir(Texto.De(AppsDoCelular[app, 1]));
            }
            else if (anterior >= 0)
            {
                // Junta com a próxima opção lida: "Tela inicial. Contatos".
                _introducaoDaLinha = Texto.De("Tela inicial");
            }
        }

        /// <summary>
        /// Pergunta ao celular qual opção está focada. A resposta não vem no
        /// mesmo frame, então é uma pergunta por vez.
        /// </summary>
        private void AtualizarSelecaoDoCelular(int agora)
        {
            switch (_etapaDaSelecao)
            {
                case EtapaDaSelecao.CarregandoTela:
                    if (_telaDoCelular == null)
                    {
                        _telaDoCelular = TelaEmUso();
                        PedirTelaEmUso();
                    }

                    if (_filmeDoCelular != null && _filmeDoCelular.IsLoaded)
                    {
                        _etapaDaSelecao = EtapaDaSelecao.ProntaPraPedir;
                        _proximaSelecaoEm = agora;
                    }
                    else if (agora - _filmePedidoEm > 2000)
                    {
                        DesistirDaSelecao("a tela do celular não carregou");
                    }
                    break;

                case EtapaDaSelecao.ProntaPraPedir:
                    // Numa tela sem lista, o celular pode não responder, e o leitor desistiria.
                    if (agora < _proximaSelecaoEm || ChamadaSemLista)
                        break;
                    // Se o celular recusa a pergunta, não há o que fechar: conta como resposta perdida.
                    if (!Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, _filmeDoCelular.Handle, "GET_CURRENT_SELECTION"))
                    {
                        PerderResposta(agora);
                        break;
                    }
                    _respostaDaSelecao = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
                    _selecaoPedidaEm = agora;
                    _etapaDaSelecao = EtapaDaSelecao.EsperandoResposta;
                    break;

                case EtapaDaSelecao.EsperandoResposta:
                    if (Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, _respostaDaSelecao))
                    {
                        int linha = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, _respostaDaSelecao);
                        _respostaDaSelecao = 0;
                        _respostasPerdidas = 0;
                        _proximaSelecaoEm = agora + IntervaloDaSelecaoMs;
                        _etapaDaSelecao = EtapaDaSelecao.ProntaPraPedir;
                        if (linha >= 0 && linha != _linhaDoCelular)
                        {
                            _linhaDoCelular = linha;
                            Log.Info($"Leitor de celular: opção {linha}, app {(_appAberto >= 0 ? AppsDoCelular[_appAberto, 0] : "tela inicial")}, estado {EstadoProLog()}.");
                        }
                    }
                    else if (agora - _selecaoPedidaEm > TempoMaximoDaRespostaMs)
                    {
                        PerderResposta(agora);
                    }
                    break;
            }
        }

        /// <summary>A pergunta da linha focada ficou sem resposta: tenta de novo daqui a pouco, ou desiste.</summary>
        private void PerderResposta(int agora)
        {
            _respostaDaSelecao = 0;
            _respostasPerdidas++;
            if (_respostasPerdidas >= RespostasPerdidasAteDesistir)
            {
                DesistirDaSelecao("o celular parou de responder");
            }
            else
            {
                _proximaSelecaoEm = agora + EsperaDepoisDeRespostaPerdidaMs;
                _etapaDaSelecao = EtapaDaSelecao.ProntaPraPedir;
            }
        }

        // Numa versão do jogo que o mod não conhece, o lugar do estado na memória pode ser outro.
        private static string EstadoProLog() =>
            MemoriaDoCelular.VersaoConhecidaDoJogo ? MemoriaDoCelular.Estado.ToString() : "desconhecido (versão do jogo)";

        private void DesistirDaSelecao(string motivo)
        {
            _etapaDaSelecao = EtapaDaSelecao.Desistiu;
            Log.Erro("Leitor de celular: sem leitura de opções até fechar o celular, porque " + motivo + ".");
            Fala.Pedir(Texto.De("Não consigo ler as opções do celular."), PrioridadeDaFala.Critica);
        }

        private static bool ScriptRodando(int hash)
        {
            // O jogo devolve o número de cópias rodando menos um: acima de zero, está rodando.
            return Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, hash) > 0;
        }

        /// <summary>Cada protagonista tem um celular de marca diferente.</summary>
        private static string TelaDoCelularDoPersonagem()
        {
            Ped jogador = Game.Player.Character;
            if (jogador != null && jogador.Exists())
            {
                switch ((PedHash)jogador.Model.Hash)
                {
                    case PedHash.Franklin:
                        return "cellphone_badger";
                    case PedHash.Trevor:
                        return "cellphone_facade";
                    case PedHash.Michael:
                        return "cellphone_ifruit";
                }
            }

            return "cellphone_ifruit";
        }
    }
}

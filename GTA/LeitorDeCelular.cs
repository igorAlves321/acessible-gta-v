using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Leitor do celular do jogo (iFruit, Badger e Facade).
    ///
    /// O que é dito:
    /// - Abrir e fechar o celular, com a marca do aparelho do personagem.
    /// - O nome do app que abriu (Contatos, Mensagens, E-mail...), descoberto
    ///   pelo script do jogo que está rodando.
    /// - A posição da opção focada ("item 3"), ao mexer no celular. O jogo
    ///   entrega o número da opção, mas não o texto dela; os nomes ficam pra
    ///   depois, e até lá o mod não chuta.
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

        private const int IntervaloDosAppsMs = 250;
        private const int IntervaloDaSelecaoMs = 200;
        private const int TempoMaximoDaRespostaMs = 1000;
        private const int EsperaDepoisDeTrocarDeTelaMs = 400;

        private enum EtapaDaSelecao { Parada, CarregandoTela, ProntaPraPedir, EsperandoResposta, Desistiu }

        private int _hashDoCelularNaMao;
        private int[] _hashesDosApps;

        private bool _celularAberto;
        private string _telaDoCelular;        // nome do filme scaleform da marca
        private int _filmeDoCelular;          // handle do filme scaleform
        private int _filmePedidoEm;

        private EtapaDaSelecao _etapaDaSelecao = EtapaDaSelecao.Parada;
        private int _respostaDaSelecao;
        private int _selecaoPedidaEm;
        private int _proximaSelecaoEm;
        private int _respostasPerdidas;

        private int _proximaChecagemDosAppsEm;
        private int _appAberto = -1;          // índice em AppsDoCelular, -1 = tela inicial

        private int _linhaDoCelular = int.MinValue;
        private int _linhaFalada = int.MinValue;
        private int _ignorarLinhaAte;
        private bool _voltouPraTelaInicial;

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
            }

            int agora = Game.GameTime;
            bool aberto = ScriptRodando(_hashDoCelularNaMao);

            // Com o menu de pausa aberto, quem fala é o menu.
            bool podeFalar = !_menuVisto;

            if (aberto && !_celularAberto)
            {
                AbrirEstadoDoCelular(agora);
                if (podeFalar)
                    Fala.Pedir(NomeDoCelular());
            }
            else if (!aberto && _celularAberto)
            {
                FecharEstadoDoCelular();
                if (podeFalar)
                    Fala.Pedir("Celular fechado");
                return;
            }

            if (!_celularAberto)
                return;

            if (agora >= _proximaChecagemDosAppsEm)
            {
                _proximaChecagemDosAppsEm = agora + IntervaloDosAppsMs;
                ChecarAppAberto(agora, podeFalar);
            }

            AtualizarSelecaoDoCelular(agora);

            // Depois de trocar de tela, o número da opção ainda é o da tela
            // anterior por alguns instantes. Espera antes de ler.
            if (agora < _ignorarLinhaAte || _linhaDoCelular == int.MinValue)
                return;

            if (_linhaDoCelular == _linhaFalada)
                return;

            _linhaFalada = _linhaDoCelular;
            string texto = "Item " + (_linhaDoCelular + 1);
            if (_voltouPraTelaInicial)
            {
                texto = "Tela inicial, " + texto;
                _voltouPraTelaInicial = false;
            }

            if (podeFalar)
                Fala.Pedir(texto);
        }

        private void AbrirEstadoDoCelular(int agora)
        {
            _celularAberto = true;
            _appAberto = -1;
            _linhaDoCelular = int.MinValue;
            _linhaFalada = int.MinValue;
            _voltouPraTelaInicial = false;
            _respostasPerdidas = 0;
            _ignorarLinhaAte = agora + EsperaDepoisDeTrocarDeTelaMs;

            string tela = TelaDoCelularDoPersonagem();
            if (tela == _telaDoCelular && _filmeDoCelular != 0
                && Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, _filmeDoCelular))
            {
                _etapaDaSelecao = EtapaDaSelecao.ProntaPraPedir;
                _proximaSelecaoEm = agora;
            }
            else
            {
                // O filme da outra marca fica carregado: soltar o filme que o
                // jogo está usando pode quebrar o celular. São no máximo três.
                _telaDoCelular = tela;
                _filmeDoCelular = Function.Call<int>(Hash.REQUEST_SCALEFORM_MOVIE, tela);
                _filmePedidoEm = agora;
                _etapaDaSelecao = EtapaDaSelecao.CarregandoTela;
            }

            Log.Info("Leitor de celular: aberto, tela " + tela + ".");
        }

        private void FecharEstadoDoCelular()
        {
            _celularAberto = false;
            _appAberto = -1;
            _linhaDoCelular = int.MinValue;
            _linhaFalada = int.MinValue;
            _respostaDaSelecao = 0;
            _etapaDaSelecao = EtapaDaSelecao.Parada;
            Log.Info("Leitor de celular: fechado.");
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
            _linhaDoCelular = int.MinValue;
            _linhaFalada = int.MinValue;
            _ignorarLinhaAte = agora + EsperaDepoisDeTrocarDeTelaMs;

            if (app >= 0)
            {
                _voltouPraTelaInicial = false;
                Log.Info("Leitor de celular: app " + AppsDoCelular[app, 0] + ".");
                if (podeFalar)
                    Fala.Pedir(AppsDoCelular[app, 1]);
            }
            else if (anterior >= 0)
            {
                // Junta com a próxima opção lida: "Tela inicial, item 2".
                _voltouPraTelaInicial = true;
            }
        }

        /// <summary>
        /// Pergunta ao celular qual opção está focada. A resposta não vem no
        /// mesmo frame, então é uma pergunta por vez, a cada 200 ms.
        /// </summary>
        private void AtualizarSelecaoDoCelular(int agora)
        {
            switch (_etapaDaSelecao)
            {
                case EtapaDaSelecao.CarregandoTela:
                    if (Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, _filmeDoCelular))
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
                    if (agora < _proximaSelecaoEm)
                        break;
                    Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, _filmeDoCelular, "GET_CURRENT_SELECTION");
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
                            Log.Info($"Leitor de celular: opção {linha}, app {(_appAberto >= 0 ? AppsDoCelular[_appAberto, 0] : "tela inicial")}.");
                        }
                    }
                    else if (agora - _selecaoPedidaEm > TempoMaximoDaRespostaMs)
                    {
                        _respostaDaSelecao = 0;
                        _respostasPerdidas++;
                        if (_respostasPerdidas >= 5)
                        {
                            DesistirDaSelecao("o celular parou de responder");
                        }
                        else
                        {
                            _proximaSelecaoEm = agora + 500;
                            _etapaDaSelecao = EtapaDaSelecao.ProntaPraPedir;
                        }
                    }
                    break;
            }
        }

        private void DesistirDaSelecao(string motivo)
        {
            _etapaDaSelecao = EtapaDaSelecao.Desistiu;
            Log.Erro("Leitor de celular: sem leitura de opções até fechar o celular, porque " + motivo + ".");
            Fala.Pedir("Não consigo ler as opções do celular.", PrioridadeDaFala.Critica);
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

        private static bool PersonagemEhProtagonista()
        {
            Ped jogador = Game.Player.Character;
            if (jogador == null || !jogador.Exists())
                return false;

            var modelo = (PedHash)jogador.Model.Hash;
            return modelo == PedHash.Michael || modelo == PedHash.Franklin || modelo == PedHash.Trevor;
        }

        private string NomeDoCelular()
        {
            // Personagem que não é um dos três: a marca não é certa, então não diz.
            if (!PersonagemEhProtagonista())
                return "Celular";

            switch (_telaDoCelular)
            {
                case "cellphone_badger":
                    return "Celular Badger";
                case "cellphone_facade":
                    return "Celular Facade";
                default:
                    return "Celular iFruit";
            }
        }
    }
}

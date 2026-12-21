using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace GtaAcessivel
{
    public enum PrioridadeDaFala
    {
        /// <summary>Informação de fundo; só fala se o leitor estiver quieto.</summary>
        Ambiente = 0,

        /// <summary>Resposta normal a uma tecla ou aviso comum.</summary>
        Informativa = 1,

        /// <summary>
        /// Aviso que precisa ser ouvido inteiro (objetivo da missão, alvo morto). Interrompe
        /// como a informativa, mas a fala automática que vem logo depois espera ele acabar.
        /// </summary>
        Importante = 2,

        /// <summary>Aviso que não pode se perder (perigo, chegada). Sempre interrompe.</summary>
        Critica = 3,
    }

    /// <summary>
    /// Toda fala do mod passa por aqui. Os recursos pedem fala durante o tick
    /// com Pedir(), e o ModPrincipal chama Despachar() uma vez no fim do tick.
    /// Assim dois recursos falando no mesmo frame não se cortam: o mais
    /// importante sai primeiro e os outros entram na fila do leitor.
    /// Nos ticks seguintes, um aviso crítico ou importante ainda sendo lido só é
    /// cortado por um crítico ou pela resposta a uma tecla; o resto entra na fila.
    /// Só é usada pela thread do script, então não precisa de trava.
    ///
    /// Se o leitor de tela cai ou reinicia, o Tolk pode parar de falar: a fala
    /// que falhou recarrega o Tolk e tenta de novo, com espera crescente entre as
    /// recargas. Se o leitor caiu e a voz do Windows assumiu, o Tolk só é
    /// recarregado quando o programa de um leitor de tela aparece aberto de novo.
    /// </summary>
    public static class Fala
    {
        private struct Pedido
        {
            public string Texto;
            public PrioridadeDaFala Prioridade;
            public bool EhResposta;
            public Action AoSair;
        }

        // Nem todo leitor diz se terminou, então o tempo de leitura é estimado pelo texto.
        // A conta é a de uma voz rápida, como a de quem usa NVDA no dia a dia: errar pra
        // mais segura os avisos de fundo depois que a fala já acabou. O teto fica abaixo
        // da validade do aviso de rumo (3 s), senão uma resposta longa faria ele sumir.
        private const int LeituraPorLetraMs = 25;
        private const int LeituraMaximaMs = 2000;

        // Já o aviso crítico ou importante é protegido com a conta de uma voz lenta: aqui errar
        // pra menos deixaria uma fala automática comum cortar o aviso no meio pra quem lê devagar.
        private const int ProtecaoDoCriticoPorLetraMs = 60;
        private const int ProtecaoDoCriticoMaximaMs = 4000;

        // Primeira recarga na hora; depois a espera dobra até 1 minuto, pra não travar o jogo sem leitor nenhum.
        private const int PrimeiraEsperaDaRecargaMs = 2000;
        private const int MaiorEsperaDaRecargaMs = 60000;

        // Conferir o leitor de agora e procurar os programas dos leitores: no máximo a cada 15 s.
        private const int ConferirLeitorMs = 15000;

        // Se o leitor aparece aberto mas o Tolk continua sem achar, as recargas se espaçam até 2 minutos.
        private const int PrimeiraProcuraDoLeitorMs = 15000;
        private const int MaiorProcuraDoLeitorMs = 120000;

        // Os programas dos leitores que o Tolk sabe usar: NVDA, JAWS, Window-Eyes e ZDSR.
        private static readonly string[] ProgramasDeLeitores = { "nvda", "jfw", "wineyes", "zdsrv" };

        // O nome que o Tolk dá à voz do Windows.
        private const string VozDoWindows = "SAPI";

        private static readonly List<Pedido> Pendentes = new List<Pedido>();
        private static int _protegidaAte;
        private static int _falaAte;
        private static bool _respondendoTecla;
        private static bool _usarSapi;
        private static bool _teveLeitorDeTela;
        private static bool _falhando;
        private static readonly EsperaCrescente Recarga = new EsperaCrescente(PrimeiraEsperaDaRecargaMs, MaiorEsperaDaRecargaMs);
        private static readonly Intervalo ConferirLeitorEm = new Intervalo(ConferirLeitorMs);
        private static readonly EsperaCrescente ProcuraDoLeitor = new EsperaCrescente(PrimeiraProcuraDoLeitorMs, MaiorProcuraDoLeitorMs);

        public static bool Ativa { get; private set; }

        public static string LeitorDetectado { get; private set; }

        /// <summary>
        /// O leitor está falando. Só a voz do Windows informa isso de verdade; com
        /// os leitores de tela (o NVDA sempre responde que não), é uma estimativa
        /// pelo tamanho do que o mod mandou falar.
        /// </summary>
        public static bool Ocupada => LeitorOcupado();

        public static void Iniciar(bool usarSapiSeNaoHouverLeitor)
        {
            if (Ativa)
                return;

            _usarSapi = usarSapiSeNaoHouverLeitor;
            try
            {
                Tolk.TentarSapi(usarSapiSeNaoHouverLeitor);
                Tolk.Carregar();
                AnotarLeitor(Tolk.DetectarLeitor());
                Ativa = true;
                Log.Info("Tolk carregado. Leitor detectado: " + (LeitorDetectado ?? "nenhum"));
            }
            catch (DllNotFoundException ex)
            {
                Log.Erro("Tolk.dll não encontrado. Coloque o Tolk.dll na pasta do GTA5.exe.", ex);
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao iniciar o Tolk.", ex);
            }
        }

        /// <summary>Liga ou desliga a voz do Windows pra quando não há leitor de tela, já valendo.</summary>
        public static void UsarVozDoWindows(bool usar)
        {
            _usarSapi = usar;
            if (Ativa)
                Recarregar(usar ? "voz do Windows ligada" : "voz do Windows desligada");
        }

        /// <summary>Roda a ação de uma tecla. O que ela falar interrompe qualquer fala: quem apertou quer ouvir.</summary>
        public static void ResponderTecla(Action acao)
        {
            _respondendoTecla = true;
            try
            {
                acao();
            }
            finally
            {
                _respondendoTecla = false;
            }
        }

        /// <summary>O jogador já seguiu em frente (navega num menu): a próxima fala pode cortar o aviso protegido.</summary>
        public static void LiberarInterrupcao() => _protegidaAte = 0;

        /// <summary>Pede uma fala. Ela sai no fim do tick atual.</summary>
        /// <param name="aoSair">Chamado se a fala sair mesmo. Uma fala de ambiente pode ser descartada.</param>
        public static void Pedir(string texto, PrioridadeDaFala prioridade = PrioridadeDaFala.Informativa, Action aoSair = null)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return;

            Pendentes.Add(new Pedido
            {
                Texto = texto,
                Prioridade = prioridade,
                EhResposta = _respondendoTecla,
                AoSair = aoSair,
            });
        }

        /// <summary>Chamado uma vez por tick pelo ModPrincipal.</summary>
        public static void Despachar()
        {
            ConferirLeitor();
            if (Pendentes.Count == 0)
                return;

            PrioridadeDaFala maior = PrioridadeDaFala.Ambiente;
            bool temResposta = false;
            foreach (var pedido in Pendentes)
            {
                temResposta |= pedido.EhResposta;
                if (pedido.Prioridade > maior)
                    maior = pedido.Prioridade;
            }

            bool protegidaNoAr = Relogio.Agora < _protegidaAte;

            if (maior == PrioridadeDaFala.Ambiente)
            {
                // Só ambiente: fala se ninguém estiver falando, sem interromper.
                if (!protegidaNoAr && !LeitorOcupado())
                {
                    foreach (var pedido in Pendentes)
                        Emitir(pedido, false);
                }
            }
            else
            {
                // A primeira fala da maior prioridade interrompe, o resto entra na fila.
                // Com um aviso crítico ou importante ainda sendo lido, fala automática que não é crítica espera.
                // Falas de ambiente são descartadas neste tick.
                bool primeira = maior == PrioridadeDaFala.Critica || temResposta || !protegidaNoAr;
                if (primeira)
                    _protegidaAte = 0;

                for (var nivel = PrioridadeDaFala.Critica; nivel > PrioridadeDaFala.Ambiente; nivel--)
                {
                    foreach (var pedido in Pendentes)
                    {
                        if (pedido.Prioridade != nivel)
                            continue;

                        Emitir(pedido, primeira);
                        if (nivel >= PrioridadeDaFala.Importante)
                            ProtegerDaFalaAutomatica(pedido.Texto, primeira);
                        primeira = false;
                    }
                }
            }

            Pendentes.Clear();
        }

        /// <summary>Guarda até quando o aviso protegido deve estar sendo lido: o da fila só começa depois do anterior.</summary>
        private static void ProtegerDaFalaAutomatica(string texto, bool interrompeu)
        {
            int agora = Relogio.Agora;
            int comeco = interrompeu ? agora : Math.Max(agora, _protegidaAte);
            _protegidaAte = comeco + TempoDeProtecaoDoCritico(texto);
        }

        /// <summary>Fala na hora, fora do ciclo do tick (ex.: ao encerrar).</summary>
        public static void FalarAgora(string texto)
        {
            Emitir(texto, true);
        }

        public static void Silenciar()
        {
            Pendentes.Clear();
            _falaAte = 0;
            if (!Ativa)
                return;

            try
            {
                Tolk.Silenciar();
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao silenciar.", ex);
            }
        }

        public static void Encerrar()
        {
            Pendentes.Clear();
            if (!Ativa)
                return;

            try
            {
                Tolk.Descarregar();
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao descarregar o Tolk.", ex);
            }
            finally
            {
                Ativa = false;
            }
        }

        private static bool LeitorOcupado()
        {
            if (!Ativa)
                return false;

            // O Tolk só sabe perguntar à voz do Windows; os leitores de tela respondem sempre "quieto".
            if (LeitorDetectado != VozDoWindows)
                return Relogio.Agora < _falaAte;

            try
            {
                return Tolk.EstaFalando();
            }
            catch
            {
                // Na dúvida, considera livre.
                return false;
            }
        }

        private static int TempoDeLeitura(string texto) => Math.Min(LeituraMaximaMs, texto.Length * LeituraPorLetraMs);

        private static int TempoDeProtecaoDoCritico(string texto) =>
            Math.Min(ProtecaoDoCriticoMaximaMs, texto.Length * ProtecaoDoCriticoPorLetraMs);

        /// <summary>Guarda até quando o leitor deve ficar falando: a fala que interrompe começa agora, a da fila vai pro fim.</summary>
        private static void AnotarFalaNoAr(string texto, bool interromper)
        {
            int agora = Relogio.Agora;
            int comeco = interromper || _falaAte < agora ? agora : _falaAte;
            _falaAte = comeco + TempoDeLeitura(texto);
        }

        private static void Emitir(Pedido pedido, bool interromper)
        {
            if (Emitir(pedido.Texto, interromper))
                pedido.AoSair?.Invoke();
        }

        /// <summary>
        /// True se a fala saiu. Sem o Tolk o mod é mudo e o log é a única saída:
        /// aí conta como saída, senão um aviso que espera sair seria pedido e
        /// logado de novo a cada checagem.
        /// Com o Tolk e sem leitor que aceite, a fala recusada não vai pro log:
        /// os avisos que esperam sair pedem de novo, e o log cresceria a cada
        /// checagem. Só a primeira recusa seguida é anotada, com o texto.
        /// </summary>
        private static bool Emitir(string texto, bool interromper)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            if (!Ativa)
            {
                Log.Info("Fala: " + texto);
                return true;
            }

            bool falou = TentarFalar(texto, interromper) || RecarregarETentar(texto, interromper);
            if (falou)
            {
                Log.Info("Fala: " + texto);
                AnotarFalaNoAr(texto, interromper);
            }
            return falou;
        }

        /// <summary>O leitor recusou a fala: recarrega o Tolk, se já deu a espera, e tenta mais uma vez.</summary>
        private static bool RecarregarETentar(string texto, bool interromper)
        {
            int agora = Relogio.Agora;
            if (!Recarga.PodeTentar(agora))
                return false;

            Recarga.Falhou(agora);
            Recarregar("o leitor não aceitou a fala");
            return TentarFalar(texto, interromper);
        }

        /// <summary>False se o leitor não aceitou. Loga só a primeira falha seguida, com o texto, e a volta.</summary>
        private static bool TentarFalar(string texto, bool interromper)
        {
            bool falou;
            Exception erro = null;
            try
            {
                falou = Tolk.Falar(texto, interromper);
            }
            catch (Exception ex)
            {
                falou = false;
                erro = ex;
            }

            if (falou && _falhando)
                Log.Info("Fala: o leitor voltou a aceitar a fala.");
            else if (!falou && !_falhando)
                Log.Erro("Fala: o leitor não aceitou \"" + texto + "\". Vou recarregar o Tolk.", erro);

            _falhando = !falou;
            if (falou)
                Recarga.Zerar();
            return falou;
        }

        /// <summary>Descarrega e carrega o Tolk de novo: é o que faz ele achar um leitor que reiniciou.</summary>
        private static void Recarregar(string motivo)
        {
            try
            {
                Tolk.Descarregar();
                Tolk.TentarSapi(_usarSapi);
                Tolk.Carregar();
                AnotarLeitor(Tolk.DetectarLeitor());
                Log.Info("Fala: Tolk recarregado (" + motivo + "). Leitor detectado: " + (LeitorDetectado ?? "nenhum"));
            }
            catch (Exception ex)
            {
                Log.Erro("Fala: não deu pra recarregar o Tolk (" + motivo + ").", ex);
            }
        }

        /// <summary>
        /// Com a voz do Windows ligada, o Tolk passa pra ela quando o leitor cai, e
        /// fica nela mesmo depois que o leitor volta. Só recarregando ele escolhe o
        /// leitor de novo, e só recarrega quando o programa de um leitor está aberto.
        /// Só vale pra quem começou com um leitor de tela.
        /// </summary>
        private static void ConferirLeitor()
        {
            if (!Ativa || !_teveLeitorDeTela || !ConferirLeitorEm.Passou(Relogio.Agora))
                return;

            try
            {
                string antes = LeitorDetectado;
                AnotarLeitor(Tolk.DetectarLeitor());
                if (LeitorDetectado != antes)
                    Log.Info("Fala: o leitor mudou de " + (antes ?? "nenhum") + " pra " + (LeitorDetectado ?? "nenhum") + ".");
            }
            catch (Exception ex)
            {
                Log.Erro("Fala: não deu pra conferir o leitor de tela.", ex);
            }

            if (LeitorDetectado != VozDoWindows)
            {
                ProcuraDoLeitor.Zerar();
                return;
            }

            // Recarregar no meio de uma fala corta ela, e sem leitor aberto não adianta nada.
            int agora = Relogio.Agora;
            if (!ProcuraDoLeitor.PodeTentar(agora) || LeitorOcupado())
                return;

            string aberto = LeitorAberto();
            if (aberto == null)
                return;

            ProcuraDoLeitor.Falhou(agora);
            Recarregar("o programa " + aberto + " está aberto de novo");
        }

        /// <summary>O nome do programa de um leitor de tela aberto agora, ou null.</summary>
        private static string LeitorAberto()
        {
            foreach (string programa in ProgramasDeLeitores)
            {
                Process[] processos = Process.GetProcessesByName(programa);
                bool aberto = processos.Length > 0;
                foreach (Process processo in processos)
                    processo.Dispose();
                if (aberto)
                    return programa;
            }

            return null;
        }

        private static void AnotarLeitor(string leitor)
        {
            LeitorDetectado = leitor;
            if (leitor != null && leitor != VozDoWindows)
                _teveLeitorDeTela = true;
        }
    }
}

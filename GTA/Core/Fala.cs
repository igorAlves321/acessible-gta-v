using System;
using System.Collections.Generic;

namespace GtaAcessivel
{
    public enum PrioridadeDaFala
    {
        /// <summary>Informação de fundo; só fala se o leitor estiver quieto.</summary>
        Ambiente = 0,

        /// <summary>Resposta normal a uma tecla ou aviso comum.</summary>
        Informativa = 1,

        /// <summary>Aviso que não pode se perder (perigo, chegada). Sempre interrompe.</summary>
        Critica = 2,
    }

    /// <summary>
    /// Toda fala do mod passa por aqui. Os recursos pedem fala durante o tick
    /// com Pedir(), e o ModPrincipal chama Despachar() uma vez no fim do tick.
    /// Assim dois recursos falando no mesmo frame não se cortam: o mais
    /// importante sai primeiro e os outros entram na fila do leitor.
    /// Nos ticks seguintes, um aviso crítico ainda sendo lido só é cortado por
    /// outro crítico ou pela resposta a uma tecla.
    /// Só é usada pela thread do script, então não precisa de trava.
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
        private const int LeituraPorLetraMs = 60;
        private const int LeituraMaximaMs = 4000;

        private static readonly List<Pedido> Pendentes = new List<Pedido>();
        private static int _criticaAte;
        private static bool _respondendoTecla;

        public static bool Ativa { get; private set; }

        public static string LeitorDetectado { get; private set; }

        /// <summary>O leitor está falando. Nem todo leitor informa isso; na dúvida, false.</summary>
        public static bool Ocupada => LeitorOcupado();

        public static void Iniciar(bool usarSapiSeNaoHouverLeitor)
        {
            if (Ativa)
                return;

            try
            {
                Tolk.TentarSapi(usarSapiSeNaoHouverLeitor);
                Tolk.Carregar();
                LeitorDetectado = Tolk.DetectarLeitor();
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

        /// <summary>O jogador já seguiu em frente (navega num menu): a próxima fala pode cortar o aviso crítico.</summary>
        public static void LiberarInterrupcao() => _criticaAte = 0;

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

            bool criticaNoAr = Relogio.Agora < _criticaAte;

            if (maior == PrioridadeDaFala.Ambiente)
            {
                // Só ambiente: fala se ninguém estiver falando, sem interromper.
                if (!criticaNoAr && !LeitorOcupado())
                {
                    foreach (var pedido in Pendentes)
                        Emitir(pedido, false);
                }
            }
            else
            {
                // A primeira fala da maior prioridade interrompe, o resto entra na fila.
                // Com um aviso crítico ainda sendo lido, fala automática comum também espera.
                // Falas de ambiente são descartadas neste tick.
                bool primeira = maior == PrioridadeDaFala.Critica || temResposta || !criticaNoAr;
                if (primeira)
                    _criticaAte = 0;

                for (var nivel = PrioridadeDaFala.Critica; nivel > PrioridadeDaFala.Ambiente; nivel--)
                {
                    foreach (var pedido in Pendentes)
                    {
                        if (pedido.Prioridade != nivel)
                            continue;

                        Emitir(pedido, primeira);
                        primeira = false;
                        if (nivel == PrioridadeDaFala.Critica)
                            _criticaAte = Relogio.Agora + Math.Min(LeituraMaximaMs, pedido.Texto.Length * LeituraPorLetraMs);
                    }
                }
            }

            Pendentes.Clear();
        }

        /// <summary>Fala na hora, fora do ciclo do tick (ex.: ao encerrar).</summary>
        public static void FalarAgora(string texto)
        {
            Emitir(texto, true);
        }

        public static void Silenciar()
        {
            Pendentes.Clear();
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

            try
            {
                return Tolk.EstaFalando();
            }
            catch
            {
                // Nem todo leitor informa isso; na dúvida, considera livre.
                return false;
            }
        }

        private static void Emitir(Pedido pedido, bool interromper)
        {
            Emitir(pedido.Texto, interromper);
            pedido.AoSair?.Invoke();
        }

        private static void Emitir(string texto, bool interromper)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return;

            Log.Info("Fala: " + texto);
            if (!Ativa)
                return;

            try
            {
                Tolk.Falar(texto, interromper);
            }
            catch (Exception ex)
            {
                Log.Erro("Falha ao falar.", ex);
            }
        }
    }
}

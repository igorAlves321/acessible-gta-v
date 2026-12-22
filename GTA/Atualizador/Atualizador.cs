using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace GtaAcessivel
{
    /// <summary>
    /// Atualizador do mod, de dentro do jogo. Um tempo depois de carregar, procura
    /// versão nova no GitHub e avisa. "Atualizar o mod", no menu Configurações,
    /// procura de novo e, se tiver, baixa e instala por cima, e diz como recarregar.
    /// Como ele é parte do mod, ele mesmo se atualiza junto.
    ///
    /// Internet e disco rodam numa tarefa à parte, pra não travar o jogo. O
    /// resultado volta pelo _resultadoDaAtualizacao e é falado no tick.
    /// </summary>
    public partial class ModPrincipal
    {
        // Espera o começo do jogo, que já fala bastante, antes de procurar.
        private const int EsperaPraProcurarMs = 30000;

        private const string ArquivoDoPacoteBaixado = "GtaAcessivel-atualizacao.zip";
        private const string ConfiguracaoDoShvdn = "ScriptHookVDotNet.ini";

        /// <summary>O que falar quando a tarefa da internet termina. Escrito fora da thread do script.</summary>
        private sealed class ResultadoDaAtualizacao
        {
            public string Fala;
            public bool Erro;
            public string Log;
        }

        private ResultadoDaAtualizacao _resultadoDaAtualizacao;
        // Escrito pela tarefa ao terminar: volatile pra o tick ver na hora.
        private volatile bool _atualizacaoEmAndamento;
        private int _procurarAtualizacaoEm = -1;

        private void TickAtualizador()
        {
            int agora = Relogio.Agora;
            if (_procurarAtualizacaoEm < 0)
            {
                _procurarAtualizacaoEm = agora + EsperaPraProcurarMs;
                ComecarTarefa(LimparVersaoAntiga);
            }
            else if (_procurarAtualizacaoEm > 0 && agora >= _procurarAtualizacaoEm && !_atualizacaoEmAndamento)
            {
                _procurarAtualizacaoEm = 0;
                if (_config.ProcurarAtualizacao)
                    ComecarTarefa(() => Procurar(instalar: false), calarErro: true);
            }

            ResultadoDaAtualizacao resultado = Interlocked.Exchange(ref _resultadoDaAtualizacao, null);
            if (resultado == null)
                return;

            if (resultado.Log != null)
                Log.Info("Atualizador: " + resultado.Log);
            if (resultado.Fala != null)
                Fala.Pedir(resultado.Fala, resultado.Erro ? PrioridadeDaFala.Critica : PrioridadeDaFala.Importante);
        }

        /// <summary>Item "Atualizar o mod": procura e, se tiver versão nova, instala.</summary>
        private void AtualizarOMod()
        {
            if (_atualizacaoEmAndamento)
            {
                Fala.Pedir(Texto.De("A atualização já está em andamento."));
                return;
            }

            _procurarAtualizacaoEm = 0;
            Fala.Pedir(Texto.De("Procurando versão nova."));
            ComecarTarefa(() => Procurar(instalar: true));
        }

        private string ValorDaAtualizacao() =>
            Texto.De("versão {0}", VersoesPublicadas.Atual.ToString(3));

        /// <param name="calarErro">
        /// Na procura automática, sem internet não é problema do jogador: o erro só vai pro log.
        /// </param>
        private void ComecarTarefa(Func<ResultadoDaAtualizacao> trabalho, bool calarErro = false)
        {
            _atualizacaoEmAndamento = true;
            Task.Run(() =>
            {
                ResultadoDaAtualizacao resultado;
                try
                {
                    resultado = trabalho();
                }
                catch (Exception ex)
                {
                    resultado = new ResultadoDaAtualizacao
                    {
                        Fala = calarErro ? null : Texto.De("Não deu pra procurar a versão nova: {0}", ex.Message),
                        Erro = true,
                        Log = ex.ToString(),
                    };
                }
                Interlocked.Exchange(ref _resultadoDaAtualizacao, resultado);
                _atualizacaoEmAndamento = false;
            });
        }

        // Daqui pra baixo roda fora da thread do script: sem native e sem Fala.

        private ResultadoDaAtualizacao LimparVersaoAntiga()
        {
            InstalacaoDoPacote.LimparAntigos(Caminhos.PastaDoJogo, Caminhos.PastaScripts, Caminhos.PastaDoMod);
            return null;
        }

        private ResultadoDaAtualizacao Procurar(bool instalar)
        {
            Version atual = VersoesPublicadas.Atual;
            VersaoPublicada nova = VersoesPublicadas.MaisNova();
            if (nova == null || nova.Numero <= atual)
            {
                return new ResultadoDaAtualizacao
                {
                    Fala = instalar ? Texto.De("Você já tem a versão mais nova, {0}.", atual.ToString(3)) : null,
                    Log = "nada mais novo que " + atual + ".",
                };
            }

            if (!instalar)
            {
                return new ResultadoDaAtualizacao
                {
                    Fala = Texto.De("Tem versão nova do GTA Acessível, {0}. Pra instalar, no menu Configurações, escolha Atualizar o mod.",
                        nova.Numero.ToString(3)),
                    Log = "versão nova " + nova.Numero + ".",
                };
            }

            return Instalar(nova);
        }

        private ResultadoDaAtualizacao Instalar(VersaoPublicada nova)
        {
            string pacote = Path.Combine(Path.GetTempPath(), ArquivoDoPacoteBaixado);
            try
            {
                VersoesPublicadas.Baixar(nova.EnderecoDoPacote, pacote);
                string motivo = InstalacaoDoPacote.Instalar(pacote, Caminhos.PastaDoJogo);
                if (motivo != null)
                {
                    return new ResultadoDaAtualizacao
                    {
                        Fala = Texto.De("A atualização parou no meio: {0}. Feche o jogo e rode o instalador de novo.", motivo.TrimEnd('.')),
                        Erro = true,
                        Log = "falhou: " + motivo,
                    };
                }

                return new ResultadoDaAtualizacao
                {
                    Fala = Texto.De("GTA Acessível atualizado pra versão {0}. {1}", nova.Numero.ToString(3), ComoRecarregar()),
                    Log = "instalada a versão " + nova.Numero + ".",
                };
            }
            finally
            {
                try { File.Delete(pacote); } catch (Exception) { }
            }
        }

        /// <summary>A tecla de recarregar do Script Hook V .NET, se tiver; senão, reabrir o jogo.</summary>
        private static string ComoRecarregar()
        {
            string ini = Path.Combine(Caminhos.PastaDoJogo, ConfiguracaoDoShvdn);
            string tecla = null;
            if (File.Exists(ini))
            {
                Match linha = Regex.Match(File.ReadAllText(ini), @"(?m)^\s*ReloadKeyBinding\s*=\s*(\w+)");
                if (linha.Success && !string.Equals(linha.Groups[1].Value, "None", StringComparison.OrdinalIgnoreCase))
                    tecla = linha.Groups[1].Value;
            }

            return tecla != null
                ? Texto.De("Aperte {0} pra recarregar o mod.", tecla)
                : Texto.De("Feche e abra o jogo pra usar a versão nova.");
        }
    }
}

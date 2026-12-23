using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace Simulador
{
    public enum FimDaEtapa { EmAndamento, Cumprida, Travou }

    /// <summary>O que aconteceu em cada etapa, pro relato.</summary>
    public sealed class ResultadoDaEtapa
    {
        public string Nome;
        public FimDaEtapa Fim;
        public int Falhas;
        public List<string> Motivos = new List<string>();
        public int DuracaoMs;
        public string Observacao;
    }

    /// <summary>
    /// Toca a missão: mostra as falas e o objetivo na tela como o jogo faz, olha
    /// se a etapa acabou ou falhou, mostra a tela de falha (pelos globais que o
    /// mod lê) e recomeça do ponto de controle quando o jogador aperta Enter.
    /// </summary>
    public sealed class Roteiro
    {
        // Os lugares que o mod lê na versão 3889 (Legendas/MemoriaDaFalha.cs).
        private const int GlobalDoEstado = 102486;
        private const int GlobalDoMotivo = 80570;
        private const int GlobalPodePular = 96637;
        private const int EstadoDoAviso = 0;
        private const int EstadoDasOpcoes = 1;
        private static readonly int ScriptDaTela = Model.Joaat("replay_controller");

        private const int DuracaoDaFalaMs = 3500;

        // Numa cena, os personagens param um pouco entre uma fala e outra.
        private const int SilencioDaCenaMs = 1500;
        private const int ObjetivoNaTelaMs = 6000;
        private const int AvisoDaFalhaMs = 2500;

        private readonly Mundo M;
        private readonly Missao _missao;
        private readonly List<Etapa> _etapas;
        private readonly Diario _diario;
        private int _indice = -1;
        private Etapa _etapa;
        private ResultadoDaEtapa _resultado;
        private int _comecouEm;
        private int _falaAtual;
        private int _proximaFalaEm;
        private int _objetivoSaiEm;
        private bool _objetivoMostrado;
        private bool _emFalha;
        private int _falhaEm;
        private HashSet<int> _coisasAntes;
        private int _vidaNoComeco;

        public readonly List<ResultadoDaEtapa> Resultados = new List<ResultadoDaEtapa>();
        public bool Acabou { get; private set; }
        public bool Concluida { get; private set; }

        public Roteiro(Mundo mundo, Missao missao, Diario diario)
        {
            M = mundo;
            _missao = missao;
            _diario = diario;
            _etapas = missao.Etapas();
        }

        public Etapa EtapaAtual => _etapa;

        public void Comecar()
        {
            M.MissaoAtiva = true;
            Proxima();
        }

        public void Passo()
        {
            if (Acabou) return;

            if (_emFalha)
            {
                TelaDeFalha();
                return;
            }

            MostrarTexto();

            if (_etapa.Cena)
            {
                if (_falaAtual >= _etapa.Falas.Count && AgoraDoTexto >= _proximaFalaEm)
                    Terminar(FimDaEtapa.Cumprida);
                return;
            }

            if (!_objetivoMostrado)
                return; // o jogador ainda não pode agir: as falas antes do objetivo

            string motivo = M.Eu.Morta ? "Morto." : _etapa.Falha?.Invoke();
            if (motivo != null)
            {
                Falhar(motivo);
                return;
            }

            if (_etapa.Concluida())
            {
                Terminar(FimDaEtapa.Cumprida);
                return;
            }

            if (Tempo.Agora - _comecouEm > _etapa.LimiteMs)
            {
                _diario.Jogo($"etapa \"{_etapa.Nome}\" passou de {_etapa.LimiteMs / 60000} min sem ser cumprida: conta como travada, e o teste pula ela.");
                _etapa.Pular?.Invoke();
                Terminar(FimDaEtapa.Travou);
            }
        }

        private void Proxima()
        {
            _indice++;
            if (_indice >= _etapas.Count)
            {
                M.MissaoAtiva = false;
                M.MusicaDeConclusao = true;
                M.Cena = false;
                M.JogoNoControle = false;
                M.LimparMarcadores();
                Concluida = true;
                Acabou = true;
                _diario.Jogo("missão concluída (a música de conclusão começa a tocar).");
                return;
            }

            _etapa = _etapas[_indice];
            _resultado = new ResultadoDaEtapa { Nome = _etapa.Nome };
            Resultados.Add(_resultado);
            Iniciar();
        }

        private void Iniciar()
        {
            _comecouEm = Tempo.Agora;
            _falaAtual = 0;
            _objetivoMostrado = false;
            _coisasAntes = new HashSet<int>(M.Coisas.Keys);
            _vidaNoComeco = M.Eu.Vida;
            M.LimparMarcadores();
            M.Cena = _etapa.Cena;
            M.NomeDaCena = _etapa.Cena ? _etapa.NomeDaCena : null;
            M.CenaComecouEm = M.TempoDaCena;
            _proximaFalaEm = AgoraDoTexto + 500;
            M.JogoNoControle = _etapa.Cena;
            _diario.Etapa(_etapa.Nome);
            _etapa.AoComecar?.Invoke();
            M.Ajuda = "";
            M.AjudaNaTela = false;
        }

        /// <summary>O relógio das falas: numa cena, elas esperam junto com a imagem.</summary>
        private int AgoraDoTexto => _etapa.Cena ? M.TempoDaCena : Tempo.Agora;

        /// <summary>As falas uma a uma, depois o objetivo; a ajuda junto do objetivo.</summary>
        private void MostrarTexto()
        {
            if (_falaAtual < _etapa.Falas.Count)
            {
                if (AgoraDoTexto < _proximaFalaEm)
                {
                    if (_etapa.Cena && _proximaFalaEm - AgoraDoTexto <= SilencioDaCenaMs) M.LegendaNaTela = false;
                    return;
                }

                string fala = _etapa.Falas[_falaAtual++];
                M.Legenda = "~z~" + fala;
                M.LegendaNaTela = true;
                _proximaFalaEm = AgoraDoTexto + DuracaoDaFalaMs + (_etapa.Cena ? SilencioDaCenaMs : 0);
                _diario.Tela("legenda: " + fala);
                return;
            }

            if (AgoraDoTexto < _proximaFalaEm) return;

            if (!_objetivoMostrado)
            {
                _objetivoMostrado = true;
                M.Cena = false;
                M.JogoNoControle = false;
                if (_etapa.Objetivo != null)
                {
                    M.Legenda = _etapa.Objetivo;
                    M.LegendaNaTela = true;
                    _objetivoSaiEm = Tempo.Agora + ObjetivoNaTelaMs;
                    _diario.Tela("objetivo: " + _etapa.Objetivo);
                }
                else
                {
                    M.LegendaNaTela = false;
                }

                if (_etapa.Ajuda != null)
                {
                    M.Ajuda = _etapa.Ajuda;
                    M.AjudaNaTela = true;
                    _diario.Tela("ajuda: " + _etapa.Ajuda);
                }
                return;
            }

            if (M.LegendaNaTela && Tempo.Agora > _objetivoSaiEm)
                M.LegendaNaTela = false; // o texto some, mas o jogo guarda a última legenda
        }

        private void Terminar(FimDaEtapa fim)
        {
            _resultado.Fim = fim;
            _resultado.DuracaoMs = Tempo.Agora - _comecouEm;
            _diario.FimDaEtapa(_resultado);
            Proxima();
        }

        private void Falhar(string motivo)
        {
            _resultado.Falhas++;
            _resultado.Motivos.Add(motivo);
            _emFalha = true;
            _falhaEm = Tempo.Agora;
            _diario.Jogo("missão falhou: " + motivo + " A tela de falha aparece.");
            M.Rotulos["SIM_MOTIVO"] = motivo;
            M.Globais[GlobalDoEstado] = EstadoDoAviso;
            M.Globais[GlobalDoEstado + 2] = 1; // tem ponto de controle
            M.Globais[GlobalDoMotivo] = "SIM_MOTIVO";
            M.Globais[GlobalPodePular] = _resultado.Falhas >= 3 ? 1 : 0;
            M.ScriptsRodando.Add(ScriptDaTela);
            M.LegendaNaTela = false;
            M.AjudaNaTela = false;
            foreach (Coisa c in M.Pessoas) if (c != M.Eu) c.Tarefa = null;
            M.Eu.Tarefa = null;
        }

        /// <summary>Com as opções na tela o jogo de verdade se pausa, e os scripts do mod param junto.</summary>
        public bool JogoParadoNaFalha => _emFalha && (int)M.Globais[GlobalDoEstado] == EstadoDasOpcoes;

        private void TelaDeFalha()
        {
            if ((int)M.Globais[GlobalDoEstado] == EstadoDoAviso && Tempo.Agora - _falhaEm > AvisoDaFalhaMs)
                M.Globais[GlobalDoEstado] = EstadoDasOpcoes;

            if ((int)M.Globais[GlobalDoEstado] != EstadoDasOpcoes)
                return;

            bool tentar = M.AcabouDeApertar(Control.FrontendAccept);
            bool pular = M.AcabouDeApertar(Control.FrontendX) && (int)M.Globais[GlobalPodePular] == 1;
            if (!tentar && !pular)
            {
                if (Tempo.Agora - _falhaEm > 120000)
                {
                    _diario.Jogo("ninguém escolheu nada na tela de falha em 2 minutos: o teste para a missão aqui.");
                    _resultado.Fim = FimDaEtapa.Travou;
                    Acabou = true;
                    M.ScriptsRodando.Remove(ScriptDaTela);
                }
                return;
            }

            M.ScriptsRodando.Remove(ScriptDaTela);
            M.Globais[GlobalDoEstado] = -1;
            _emFalha = false;

            // Volta pro ponto de controle: some o que a etapa criou, vida cheia e a etapa de novo.
            foreach (int h in M.Coisas.Keys.Where(h => !_coisasAntes.Contains(h)).ToList())
                M.Apagar(M.Coisas[h]);
            M.Eu.Vida = Math.Max(_vidaNoComeco, 150);
            M.Procurado = 0;

            if (pular)
            {
                _diario.Jogo("o jogador escolheu pular o trecho.");
                _etapa.Pular?.Invoke();
                _resultado.Observacao = "pulada na tela de falha";
                Terminar(FimDaEtapa.Travou);
                return;
            }

            _diario.Jogo("o jogador escolheu tentar de novo: a etapa recomeça.");
            Iniciar();
        }
    }
}

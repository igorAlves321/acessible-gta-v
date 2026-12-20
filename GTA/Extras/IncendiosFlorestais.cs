using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// De vez em quando começa um incêndio no mato, longe da cidade e do
    /// jogador, avisa onde ele está e apaga tudo quando ele acaba, quando a
    /// opção é desligada ou quando algo interrompe o jogo livre. Com a outra
    /// opção, um fogo de verdade perto do jogador que pega no mato também vira
    /// incêndio (FogoQueViraIncendio). Um incêndio por vez; como ele cresce
    /// fica no IncendioNoMato. Chegando perto, quem guia é o aviso de fogo.
    /// </summary>
    public sealed class IncendiosFlorestais
    {
        private const int IntervaloDaConferenciaMs = 1000;
        private const int IntervaloDeEspalharMs = 4000;
        private const int IntervaloDeApagarMs = 3000;

        /// <summary>Depois disso o incêndio para de crescer e começa a se apagar.</summary>
        private const int DuracaoDoIncendioMs = 4 * 60 * 1000;

        // Ao ligar, o primeiro vem logo, pra quem ligou saber que funciona.
        private const int AtePrimeiroIncendioMs = 30 * 1000;

        private const int EntreTentativasMs = 20 * 1000;
        private const int MsPorMinuto = 60 * 1000;
        private const int MinutosEntreIncendiosMinimo = 1;
        private const int MinutosEntreIncendiosMaximo = 60;

        // Perto o bastante pro cenário estar carregado, longe o bastante pra não ser em cima do jogador.
        private const float DistanciaMinimaDoComeco = 150f;
        private const float DistanciaMaximaDoComeco = 350f;
        private const int PontosPorTentativa = 6;

        /// <summary>Com o jogador mais longe que isso, o incêndio some.</summary>
        private const float LongeDemais = 700f;

        /// <summary>Metros além do raio do incêndio que acabou em que fogo não vira incêndio novo por um tempo.</summary>
        private const float MargemDoQueAcabou = 15f;

        private const int TentativasAteAvisarSemMato = 6;
        private const int FalhasAteAvisar = 3;

        private readonly Interrupcao _interrupcao = new Interrupcao();
        private readonly Intervalo _conferencia = new Intervalo(IntervaloDaConferenciaMs);
        private readonly Intervalo _espalhar = new Intervalo(IntervaloDeEspalharMs);
        private readonly Intervalo _apagar = new Intervalo(IntervaloDeApagarMs);
        private readonly Random _sorte = new Random();
        private readonly FogoQueViraIncendio _fogoPerto = new FogoQueViraIncendio();

        private IncendioNoMato _atual;
        private bool _anunciado;

        // O incêndio de agora nasceu de um fogo que o mod não acendeu: o anúncio diz isso.
        private bool _nasceuDeFogo;

        // O fim do incêndio dito com o menu de pausa aberto se perderia: espera o menu fechar.
        private string _falaDoFim;
        private bool _ligado;
        private bool _sorteadosLigados;
        private int _proximoEm;
        private int _tentativasSemMato;
        private bool _avisouSemMato;
        private int _falhasSeguidas;
        private bool _avisouFalha;

        private static Ped Eu => Game.Player.Character;

        /// <summary>Chamado a cada tick.</summary>
        /// <param name="deTemposEmTempos">A opção "Incêndios florestais": um incêndio sorteado de vez em quando.</param>
        /// <param name="deFogoPerto">A opção "Fogo perto vira incêndio".</param>
        /// <param name="minutosEntre">Espera entre o fim de um incêndio e o próximo.</param>
        /// <param name="calado">Não anuncia agora; o anúncio espera.</param>
        public void Tick(bool deTemposEmTempos, bool deFogoPerto, int minutosEntre, bool calado)
        {
            int agora = Game.GameTime;
            if (!AcompanharOpcao(deTemposEmTempos || deFogoPerto, agora))
                return;

            AcompanharSorteados(deTemposEmTempos, agora);

            if (!calado)
                DizerFim();
            if (Game.IsPaused || !_conferencia.Passou(agora))
                return;

            if (_atual != null)
                Acompanhar(agora, minutosEntre, calado);
            else if (deFogoPerto && TentarComecarDoFogo(agora))
                return;
            else if (deTemposEmTempos)
                TentarComecar(agora);
        }

        /// <summary>Apaga tudo sem falar. Ligar de novo recomeça a espera do primeiro.</summary>
        public void Desfazer()
        {
            _ligado = false;
            _sorteadosLigados = false;
            _falaDoFim = null;
            ApagarAtual();
        }

        /// <summary>"250 metros a noroeste, 6 focos", ou "nenhum".</summary>
        public string MaisPerto()
        {
            if (!_ligado)
                return Texto.De("nenhum, a opção está desligada");
            if (_atual == null || !_anunciado)
                return Texto.De("nenhum");

            int focos = _atual.FocosQueimando;
            return Onde(_atual.FocoMaisPerto(Eu.Position)) + ", "
                + (focos == 1 ? Texto.De("1 foco") : Texto.De("{0} focos", focos));
        }

        /// <summary>
        /// Os sorteados recém-ligados esperam o primeiro do zero, mesmo que a outra
        /// opção já estivesse ligada e o resto continue rodando.
        /// </summary>
        private void AcompanharSorteados(bool ligados, int agora)
        {
            if (ligados && !_sorteadosLigados)
            {
                _proximoEm = agora + AtePrimeiroIncendioMs;
                _tentativasSemMato = 0;
                _avisouSemMato = false;
            }

            _sorteadosLigados = ligados;
        }

        /// <summary>False enquanto as duas opções estão desligadas.</summary>
        private bool AcompanharOpcao(bool ligado, int agora)
        {
            if (!ligado)
            {
                if (_ligado || _atual != null)
                    Desfazer();
                return false;
            }

            if (!_ligado)
            {
                _ligado = true;
                _falhasSeguidas = 0;
                _avisouFalha = false;
                _fogoPerto.Zerar();
            }

            return true;
        }

        private void TentarComecar(int agora)
        {
            if (agora < _proximoEm || Game.IsMissionActive || MomentoDoJogo.MotivoPraNaoAgir() != null)
                return;

            _proximoEm = agora + EntreTentativasMs;
            if (!AcharMato(Eu.Position, out Vector3 chao))
            {
                AvisarSemMato();
                return;
            }

            _tentativasSemMato = 0;
            Acender(chao, agora, false);
        }

        /// <summary>Um fogo de verdade perto pegou no mato: começa um incêndio ali. True se começou.</summary>
        private bool TentarComecarDoFogo(int agora)
        {
            if (Game.IsMissionActive || MomentoDoJogo.MotivoPraNaoAgir() != null
                || !_fogoPerto.Pegou(Eu, agora, out Vector3 chao))
                return false;

            Acender(chao, agora, true);
            return true;
        }

        private void Acender(Vector3 chao, int agora, bool deFogo)
        {
            _atual = IncendioNoMato.Comecar(chao, agora, _sorte);
            _anunciado = false;
            _nasceuDeFogo = deFogo;
            _interrupcao.Comecar();
            _espalhar.Reiniciar(agora);
            Log.Info((deFogo ? "Fogo perto virou incêndio no mato em " : "Incêndio no mato começou em ") + chao + ".");
        }

        private bool AcharMato(Vector3 aqui, out Vector3 chao)
        {
            for (int i = 0; i < PontosPorTentativa; i++)
            {
                double angulo = _sorte.NextDouble() * 2 * Math.PI;
                float distancia = DistanciaMinimaDoComeco
                    + (float)_sorte.NextDouble() * (DistanciaMaximaDoComeco - DistanciaMinimaDoComeco);
                Vector3 ponto = aqui + new Vector3((float)Math.Cos(angulo), (float)Math.Sin(angulo), 0f) * distancia;
                if (LugarDeIncendio.TentarChao(ponto, out chao))
                    return true;
            }

            chao = Vector3.Zero;
            return false;
        }

        private void Acompanhar(int agora, int minutosEntre, bool calado)
        {
            string motivo = _interrupcao.Motivo();
            if (motivo != null)
            {
                if (_anunciado)
                    _falaDoFim = Texto.De("Incêndio no mato apagado: {0}.", motivo);
                ApagarAtual();
                AdiarProximo(agora, minutosEntre);
                return;
            }

            if (Geometria.Distancia2D(Eu.Position, _atual.Centro) > LongeDemais)
            {
                // Longe assim ele não importa pro jogador, e o cenário dele nem está carregado.
                Log.Info("Incêndio no mato apagado: o jogador se afastou.");
                Terminar(agora, minutosEntre);
                return;
            }

            _atual.ConferirApagados(agora);
            if (_atual.Acabou)
            {
                if (_anunciado)
                    _falaDoFim = Texto.De("O incêndio no mato apagou.");
                Terminar(agora, minutosEntre);
                return;
            }

            if (!calado)
                AnunciarSeAcendeu();
            Avancar(agora);
        }

        /// <summary>Cresce até a duração acabar; depois apaga um foco por vez.</summary>
        private void Avancar(int agora)
        {
            if (agora - _atual.ComecouEm < DuracaoDoIncendioMs)
            {
                if (_espalhar.Passou(agora))
                    _atual.Espalhar(Eu.Position, agora);
            }
            else if (_apagar.Passou(agora))
            {
                _atual.ApagarUmFoco();
            }
        }

        private void DizerFim()
        {
            if (_falaDoFim == null)
                return;

            Fala.Pedir(_falaDoFim);
            _falaDoFim = null;
        }

        private void AnunciarSeAcendeu()
        {
            if (_anunciado || !_atual.Confirmado)
                return;

            _anunciado = true;
            _falhasSeguidas = 0;
            _avisouSemMato = false;
            Fala.Pedir(_nasceuDeFogo
                ? Texto.De("O fogo pegou no mato, {0}.", Onde(_atual.Centro))
                : Texto.De("Incêndio no mato, {0}.", Onde(_atual.Centro)));
        }

        private void Terminar(int agora, int minutosEntre)
        {
            if (!_atual.Confirmado)
                AnotarFalha();

            ApagarAtual();
            AdiarProximo(agora, minutosEntre);
        }

        private void AdiarProximo(int agora, int minutosEntre)
        {
            int minutos = Numeros.Limitar(minutosEntre, MinutosEntreIncendiosMinimo, MinutosEntreIncendiosMaximo);
            _proximoEm = agora + minutos * MsPorMinuto;
        }

        private void ApagarAtual()
        {
            // O fogo que sobrar em volta do que acabou não pode acender outro logo em seguida.
            if (_atual != null)
                _fogoPerto.IgnorarEmVolta(_atual.Centro, IncendioNoMato.RaioMaximo + MargemDoQueAcabou, Game.GameTime);
            _atual?.ApagarTudo();
            _atual = null;
            _anunciado = false;
        }

        /// <summary>Sem mato por perto o incêndio só espera. Diz isso uma vez, pra opção não parecer quebrada.</summary>
        private void AvisarSemMato()
        {
            _tentativasSemMato++;
            if (_avisouSemMato || _tentativasSemMato < TentativasAteAvisarSemMato)
                return;

            _avisouSemMato = true;
            Fala.Pedir(Texto.De("Incêndios florestais: nenhum mato por perto. O próximo espera você ir pro campo."));
        }

        /// <summary>O fogo não pegou nenhuma vez seguida: avisa, porque a opção ficaria muda pra sempre.</summary>
        private void AnotarFalha()
        {
            _falhasSeguidas++;
            Log.Info("Incêndio no mato não pegou fogo (" + _falhasSeguidas + " seguidas).");
            if (_avisouFalha || _falhasSeguidas < FalhasAteAvisar)
                return;

            _avisouFalha = true;
            Fala.Pedir(Texto.De("Incêndios florestais: o jogo não acendeu o fogo. Veja o log."), PrioridadeDaFala.Critica);
        }

        /// <summary>"250 metros a noroeste": longe, o ponto cardeal muda menos que o lado.</summary>
        private static string Onde(Vector3 alvo)
        {
            Vector3 aqui = Eu.Position;
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(aqui, alvo)) + " "
                + Bussola.Direcao(alvo - aqui);
        }
    }
}

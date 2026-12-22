using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Inimigos por perto: varredura, avisos falados e bipes do lado de cada um.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaVarreduraDeInimigosMs = 500;
        private const int ValidadeDosInimigosMs = 2000;
        private const float RaioMinimoDosInimigos = 10f;

        // O bipe do inimigo espera o do radar acabar, mas não pra sempre.
        private const int FolgaDepoisDoRadarMs = 60;
        private const int EsperaMaximaPeloRadarMs = 250;

        private readonly Intervalo _varreduraDeInimigos = new Intervalo(IntervaloDaVarreduraDeInimigosMs);
        private readonly VigiaDeInimigos _vigiaDeInimigos = new VigiaDeInimigos();
        private readonly RondaDeBipes _rondaDeBipes = new RondaDeBipes();

        private List<Ped> _inimigos = new List<Ped>();
        private List<Ped> _marcadasDeVermelho = new List<Ped>();
        private List<Ped> _quemFazRefem = new List<Ped>();
        private bool _procurouInimigos;
        private int _procurouInimigosEm;

        private float RaioDosInimigos => Math.Max(RaioMinimoDosInimigos, _config.Combate.RaioDosInimigos);

        /// <summary>A última varredura terminou e foi há pouco: dá pra confiar em "nenhum".</summary>
        private bool InimigosEmDia =>
            _procurouInimigos && Game.GameTime - _procurouInimigosEm <= ValidadeDosInimigosMs;

        private void TickInimigos()
        {
            if (_varreduraDeInimigos.Passou(Game.GameTime))
            {
                ProcurarInimigos();
                AvisarSobreInimigos();
            }

            if (_config.Combate.BiparInimigos)
                BiparProximoInimigo(Relogio.Agora);
        }

        private void ProcurarInimigos()
        {
            // Se a busca falhar no meio, a lista antiga deixa de valer.
            _procurouInimigos = false;

            Ped jogador = Game.Player.Character;

            // Segurança do mod nunca é inimigo, nem alvo da mira presa.
            Ped[] pessoas = Array.FindAll(
                World.GetNearbyPeds(jogador, RaioDosInimigos), p => !Segurancas.EhSeguranca(p));
            _inimigos = DetectorDeInimigos.Filtrar(pessoas, jogador);

            // Um tiro sem querer faz o amigo brigar, mas matar ele ainda falha a missão.
            _inimigos.RemoveAll(EhAmigoDaMissao);
            _marcadasDeVermelho = DetectorDeMarcadasDeVermelho.Filtrar(pessoas, _inimigos, jogador);
            _quemFazRefem = TravaNaMissao
                ? DetectorDeQuemFazRefem.Filtrar(pessoas, EhProtagonista, EhAmigoDaMissao)
                : new List<Ped>();
            _retornoDeTiro.Acompanhar(pessoas, jogador, Game.GameTime);

            _procurouInimigos = true;
            _procurouInimigosEm = Game.GameTime;
        }

        /// <summary>Os da última varredura que continuam vivos, do mais perto pro mais longe.</summary>
        private List<Ped> InimigosVivos()
        {
            // IsDead também é true pra quem já sumiu do mundo.
            _inimigos.RemoveAll(inimigo => inimigo.IsDead);
            return _inimigos;
        }

        /// <summary>
        /// Em quem a mira presa pode segurar: os inimigos e, sem nenhum, quem a missão
        /// marcou de vermelho (os reféns do Prólogo). Com inimigo por perto, só ele, pra
        /// mira nunca ir pra um refém no meio do tiroteio. Quem foge não é refém: em missão,
        /// o marcado que corre entra junto dos inimigos, senão escaparia, e o que o objetivo manda matar também.
        /// Quem segura um personagem do jogador passa na frente de todos: o refém tem prazo.
        /// </summary>
        private List<Ped> AlvosDaMiraEmPessoas()
        {
            _quemFazRefem.RemoveAll(pessoa => pessoa.IsDead);
            if (_quemFazRefem.Count > 0)
                return _quemFazRefem;

            List<Ped> inimigos = InimigosVivos();
            _marcadasDeVermelho.RemoveAll(pessoa => pessoa.IsDead);
            if (inimigos.Count == 0)
                return _marcadasDeVermelho;

            // Quando o objetivo manda matar, o marcado é o alvo, e não um refém.
            List<Ped> daMissao = TravaNaMissao
                ? _marcadasDeVermelho.FindAll(pessoa => _objetivoDeAtirar || pessoa.IsFleeing)
                : new List<Ped>();
            if (daMissao.Count == 0)
                return inimigos;

            daMissao.AddRange(inimigos);
            return daMissao;
        }

        private void AvisarSobreInimigos()
        {
            if (!_config.Combate.AvisarInimigos)
            {
                _vigiaDeInimigos.Esquecer();
                return;
            }

            List<Ped> inimigos = InimigosVivos();
            bool procurado = Game.Player.WantedLevel > 0;
            switch (_vigiaDeInimigos.Atualizar(inimigos.Count, procurado, Game.GameTime))
            {
                case AvisoDeInimigos.PerigoNovo:
                    Fala.Pedir(Resumir(inimigos), PrioridadeDaFala.Critica);
                    break;
                case AvisoDeInimigos.NumeroMudou:
                    Fala.Pedir(Resumir(inimigos));
                    break;
                case AvisoDeInimigos.SumiramMasProcurado:
                    Fala.Pedir(Texto.De("Nenhum inimigo por perto, mas a polícia ainda procura você."));
                    break;
                case AvisoDeInimigos.PerigoAcabou:
                    Fala.Pedir(Texto.De("O perigo acabou."));
                    break;
            }
        }

        /// <summary>"3 inimigos. Policial, 20 metros, à direita."</summary>
        private static string Resumir(List<Ped> inimigos)
        {
            string quantos = inimigos.Count == 1 ? Texto.De("1 inimigo.") : Texto.De("{0} inimigos.", inimigos.Count);
            return quantos + " " + DescreverPosicao(inimigos[0]) + ".";
        }

        private static string DescreverPosicao(Ped pessoa)
        {
            return QuemEPessoa(pessoa) + ", " + TextoDePosicao.DoJogadorAte(pessoa.Position);
        }

        private void BiparProximoInimigo(int agora)
        {
            int atraso = _rondaDeBipes.AtrasoMs(agora);
            if (atraso < 0 || !InimigosEmDia)
                return;

            bool radarAcabouDeBipar = agora - _ultimoBipe < FolgaDepoisDoRadarMs;
            if (radarAcabouDeBipar && atraso < EsperaMaximaPeloRadarMs)
                return;

            List<Ped> inimigos = InimigosVivos();
            if (inimigos.Count == 0)
                return;

            TocarBipeDoInimigo(inimigos[_rondaDeBipes.Proximo(inimigos.Count, agora)]);

            // O radar conta o intervalo mínimo dele a partir do fim deste bipe.
            _ultimoBipe = agora + (int)(SonsDoCombate.DuracaoDoInimigo * 1000f);
        }

        private void TocarBipeDoInimigo(Ped inimigo)
        {
            Entity eu = Corpo.De(Game.Player.Character);
            Vector3 posicao = inimigo.Position;
            Geometria.LadoDoAlvo(eu, posicao, out float frente, out float direita);

            float proximidade = 1f - eu.Position.DistanceTo(posicao) / RaioDosInimigos;
            SonsDoCombate.Inimigo(direita, frente < 0f, proximidade, Numeros.Limitar01(_config.Combate.Volume));
        }
    }
}

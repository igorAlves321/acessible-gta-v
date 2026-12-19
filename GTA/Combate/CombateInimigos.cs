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

        // Menos que isso de altura é o mesmo andar; não vale a fala.
        private const float DesnivelQueImporta = 3f;

        // O bipe do inimigo espera o do radar acabar, mas não pra sempre.
        private const int FolgaDepoisDoRadarMs = 60;
        private const int EsperaMaximaPeloRadarMs = 250;

        private readonly Intervalo _varreduraDeInimigos = new Intervalo(IntervaloDaVarreduraDeInimigosMs);
        private readonly VigiaDeInimigos _vigiaDeInimigos = new VigiaDeInimigos();
        private readonly RondaDeBipes _rondaDeBipes = new RondaDeBipes();

        private List<Ped> _inimigos = new List<Ped>();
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
            _retornoDeTiro.Acompanhar(pessoas, jogador);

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
                    Fala.Pedir("Nenhum inimigo por perto, mas a polícia ainda procura você.");
                    break;
                case AvisoDeInimigos.PerigoAcabou:
                    Fala.Pedir("O perigo acabou.");
                    break;
            }
        }

        /// <summary>"3 inimigos. Policial, 20 metros, à direita."</summary>
        private static string Resumir(List<Ped> inimigos)
        {
            string quantos = inimigos.Count == 1 ? "1 inimigo. " : inimigos.Count + " inimigos. ";
            return quantos + DescreverPosicao(inimigos[0]) + ".";
        }

        private static string DescreverPosicao(Ped pessoa)
        {
            Entity eu = Corpo.De(Game.Player.Character);
            Geometria.LadoDoAlvo(eu, pessoa.Position, out float frente, out float direita);

            float desnivel = pessoa.Position.Z - eu.Position.Z;
            string altura = Math.Abs(desnivel) < DesnivelQueImporta ? "" : desnivel > 0f ? ", acima" : ", abaixo";

            return QuemEPessoa(pessoa)
                + ", " + TextoDeDistancia.Metros(eu.Position.DistanceTo(pessoa.Position))
                + ", " + Bussola.LadoRelativo(frente, direita) + altura;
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

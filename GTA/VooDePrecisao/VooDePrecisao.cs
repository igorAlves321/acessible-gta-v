using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Voo de precisão: o que o piloto automático não faz, porque pede chegar num
    /// ponto exato (pairar, engatar, pousar o paraquedas, entrar num avião).
    ///
    /// - Ctrl+NumPad 8, um toque: fala a altura do chão e onde está o alvo.
    /// - Ctrl+NumPad 8, dois toques: liga ou desliga os tons de voo (TonsDoVoo).
    ///
    /// O alvo é o mesmo em tudo: o marcador que o bipe segue, o waypoint ou o
    /// marcador mais perto (AlvoDePrecisao). Os arquivos desta pasta:
    /// - AlturaDeVoo: se está voando ou de paraquedas, e a altura.
    /// - SituacaoDePrecisao: o texto da situação.
    /// - TonsDoVoo: os bipes de altura e do alvo.
    /// O menu fica em GTA/Menu/MenuDoVooDePrecisao.cs.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int JanelaDoToqueDuploDoVooMs = 350;

        private int _ultimoToqueDoVoo;
        private bool _temToqueDoVoo;
        private int _proximoTomDoVoo;

        private ConfiguracaoDoVooDePrecisao Precisao => _config.Voos.Precisao;

        /// <summary>Ctrl+NumPad 8: um toque fala a situação, dois ligam ou desligam os tons.</summary>
        private void SituacaoOuTonsDeVoo()
        {
            int agora = Relogio.Agora;
            bool toqueDuplo = _temToqueDoVoo && agora - _ultimoToqueDoVoo <= JanelaDoToqueDuploDoVooMs;
            if (!toqueDuplo)
            {
                _temToqueDoVoo = true;
                _ultimoToqueDoVoo = agora;
                FalarSituacaoDoVoo();
                return;
            }

            _temToqueDoVoo = false;
            AlternarTonsDeVoo();
        }

        private void FalarSituacaoDoVoo() => Fala.Pedir(LerSituacaoDoVoo());

        private string LerSituacaoDoVoo() =>
            SituacaoDePrecisao.Descrever(Game.Player.Character, LerAlvoDePrecisao(), ExtrasDaSituacaoDoVoo());

        /// <summary>O que cada parte do voo de precisão acrescenta à situação. Parte nova é uma linha aqui.</summary>
        private IEnumerable<string> ExtrasDaSituacaoDoVoo()
        {
            yield return SituacaoDoGancho();
            yield return SituacaoDoParaquedas();
        }

        private void AlternarTonsDeVoo()
        {
            Precisao.TonsDeVoo = !Precisao.TonsDeVoo;
            _config.Salvar();
            if (Precisao.TonsDeVoo)
            {
                Tons.TentarDeNovo();
                _proximoTomDoVoo = 0;
            }

            Fala.Pedir(Texto.De("Tons de voo") + ": " + TextoDeEstado.LigadoOuDesligado(Precisao.TonsDeVoo) + ".");
        }

        /// <summary>Roda todo frame. Cada parte do voo de precisão é uma linha aqui.</summary>
        private void TickVooDePrecisao()
        {
            if (Game.IsPaused || Game.IsLoading)
                return;

            Proteger("nos tons de voo", TocarTonsDeVoo, DesligarTonsPorErro);
            Proteger("no paraquedas", ConferirParaquedas, LargarPousoGuiado);
        }

        private void TocarTonsDeVoo()
        {
            if (!Precisao.TonsDeVoo)
                return;

            Ped eu = Game.Player.Character;
            int agora = Game.GameTime;
            if (agora < _proximoTomDoVoo || agora - _ultimoBipe < IntervaloMinimoEntreBipes)
                return;
            if (!eu.Exists() || !AlturaDeVoo.Medir(eu, out float altura))
                return;

            _proximoTomDoVoo = agora + TonsDoVoo.RitmoMs(altura);
            float volume = Numeros.Limitar01(Precisao.VolumeDosTons);
            Tons.Tocar(TonsDoVoo.DaAltura(altura, volume));

            AlvoDePrecisao alvo = LerAlvoDePrecisao();
            if (alvo != null && alvo.Existe)
                Tons.Tocar(TomDoAlvoDeVoo(eu, alvo, volume));

            // O radar e os outros bipes esperam o fim do par.
            _ultimoBipe = agora + TonsDoVoo.DuracaoDoParMs;
        }

        /// <summary>Bem em cima: dentro do raio em que pairar, engatar ou pousar acerta o alvo.</summary>
        private const float RaioEmCimaDoAlvo = 3f;

        private static Tom TomDoAlvoDeVoo(Ped eu, AlvoDePrecisao alvo, float volume)
        {
            Entity corpo = Corpo.De(eu);
            Vector3 la = new Vector3(alvo.Posicao.X, alvo.Posicao.Y, alvo.Topo);
            Vector3 ateLa = la - corpo.Position;

            Geometria.LadoDoAlvo(corpo, la, out float frente, out float direita);
            float distancia = ateLa.Length();
            float subida = distancia < 0.1f ? 0f : ateLa.Z / distancia;
            bool emCima = Geometria.Distancia2D(corpo.Position, la) <= RaioEmCimaDoAlvo;
            return TonsDoVoo.DoAlvo(frente, direita, subida, emCima, volume);
        }

        private void DesligarTonsPorErro()
        {
            // O Proteger já falou o erro: falta dizer que os tons pararam.
            Precisao.TonsDeVoo = false;
            Fala.Pedir(Texto.De("Tons de voo desligados."), PrioridadeDaFala.Critica);
        }
    }
}

using System;

namespace GtaAcessivel
{
    /// <summary>
    /// Bipes do radar: qual zona bipa, em que ritmo e com que som.
    /// </summary>
    public partial class ModPrincipal
    {
        // Ritmo de cada faixa de distância, em ms entre bipes (longe -> encostando).
        private static readonly int[] RitmoPorFaixa = { 650, 420, 260, 140, 70 };

        // Coisa parada que já bipou isso tudo do mesmo jeito passa a só lembrar que está ali.
        private const int BipesAteAcalmar = 4;
        private const int RitmoDeLembrete = 1200;
        private const int IntervaloMinimoEntreBipes = 80;

        private const float DuracaoDoBipeCurto = 0.035f; // segundos
        private const float DuracaoDoBipe = 0.06f;

        private int _ultimoBipe;

        private void TocarBipesDoRadar(int agora)
        {
            int detalhe = _config.Radar.Detalhe;
            if (detalhe <= 0)
                return;

            // Menu de pausa aberto pelo leitor: o jogo não pausa, mas o radar fica quieto.
            if (MenuDePausaAberto)
                return;

            int vencedora = ZonaMaisUrgente(detalhe);
            if (vencedora < 0 || AssistenteJaCuidaDe(_zonas[vencedora]))
                return;

            for (int i = 0; i < _zonas.Length; i++)
            {
                bool principal = i == vencedora;
                if (!principal && detalhe < 3)
                    continue;
                if (!ZonaPodeBipar(i, detalhe))
                    continue;

                ZonaDoRadar zona = _zonas[i];
                if (zona.ProximoBipe != 0 && agora - zona.ProximoBipe < 0)
                    continue;
                if (agora - _ultimoBipe < IntervaloMinimoEntreBipes)
                    continue;

                TocarBipeDaZona(i, zona);
                _ultimoBipe = agora;
                zona.BipesIguais++;
                zona.ProximoBipe = agora + RitmoDaZona(zona) * (principal ? 1 : 2);
            }
        }

        /// <summary>Uma voz por vez: a zona mais perto ganha. Coisa andando pesa o dobro.</summary>
        private int ZonaMaisUrgente(int detalhe)
        {
            int vencedora = -1;
            float melhor = float.MaxValue;
            for (int i = 0; i < _zonas.Length; i++)
            {
                if (!ZonaPodeBipar(i, detalhe))
                    continue;

                float urgencia = _zonas[i].DistanciaRelativa / (_zonas[i].Movendo ? 2f : 1f);
                if (urgencia < melhor)
                {
                    melhor = urgencia;
                    vencedora = i;
                }
            }

            return vencedora;
        }

        /// <summary>
        /// Com o assistente de direção olhando à frente e avisando com tons, quem
        /// avisa no dia a dia é ele. O radar só bipa quando a coisa já está perto
        /// (menos de 30% do alcance ou uns 4 segundos), pra não tocar por cima.
        /// Se o assistente não está agindo (passageiro, barco, ré), o radar avisa
        /// de longe normalmente.
        /// </summary>
        private bool AssistenteJaCuidaDe(ZonaDoRadar zona)
        {
            if (!_assistenteAgindo || !_config.TonsDoAssistenteDeDirecao)
                return false;

            float segundosAteBater = zona.Distancia / Math.Max(_velocidadeDoRadar, 1f);
            return zona.Faixa < ZonaDoRadar.FaixaEncostando
                && zona.DistanciaRelativa >= 0.3f
                && segundosAteBater >= 4f;
        }

        private bool ZonaPodeBipar(int indice, int detalhe)
        {
            ZonaDoRadar zona = _zonas[indice];
            if (zona.Faixa < 0)
                return false;

            bool parede = zona.Tipo == TipoDeObstaculo.Parede || zona.Tipo == TipoDeObstaculo.Baixo;
            if (parede && !_radarNoCarro && !_config.Radar.BiparParedesAPe)
                return false;

            if (indice == ZonaAtras)
            {
                if (!_andandoDeRe)
                    return false;
            }
            else if (_config.Radar.SoNaFrente != (indice == ZonaCaminho))
            {
                return false;
            }

            return detalhe != 1 || zona.Faixa >= ZonaDoRadar.FaixaEncostando;
        }

        private static int RitmoDaZona(ZonaDoRadar zona)
        {
            bool soLembrar = !zona.Movendo && zona.BipesIguais > BipesAteAcalmar;
            return soLembrar ? RitmoDeLembrete : RitmoPorFaixa[zona.Faixa];
        }

        private void TocarBipeDaZona(int indice, ZonaDoRadar zona)
        {
            float nota = NotaDoTipo(zona);
            // Desliza até 3 semitons: pra cima chegando perto, pra baixo se afastando.
            float semitons = Numeros.Limitar(zona.Aproximacao * 0.5f, -3f, 3f);
            float notaFinal = nota * (float)Math.Pow(2.0, semitons / 12.0);

            bool curto = zona.Tipo == TipoDeObstaculo.Baixo
                || (zona.Tipo == TipoDeObstaculo.Veiculo && !zona.VeiculoAndando);
            float forca = zona.Faixa >= ZonaDoRadar.FaixaEncostando ? 0.9f : 0.55f;

            var tom = new Tom
            {
                Frequencia = nota,
                FrequenciaFinal = notaFinal,
                Duracao = curto ? DuracaoDoBipeCurto : DuracaoDoBipe,
                Volume = forca * Numeros.Limitar01(_config.Radar.Volume),
                Lado = Numeros.Limitar(zona.Lado * 1.4f, -1f, 1f),
                Onda = OndaDoTipo(zona.Tipo),
            };

            if (indice == ZonaAtras)
            {
                // Atrás: no meio, uma oitava abaixo e em dois toques curtos.
                tom.Frequencia /= 2f;
                tom.FrequenciaFinal /= 2f;
                tom.Duracao = DuracaoDoBipeCurto;
                tom.Lado = 0f;
                Tons.Tocar(tom);
                tom.Atraso = 0.07f;
            }

            Tons.Tocar(tom);
        }

        private float NotaDoTipo(ZonaDoRadar zona)
        {
            ConfiguracaoDoRadar radar = _config.Radar;
            switch (zona.Tipo)
            {
                case TipoDeObstaculo.Pessoa:
                    return radar.NotaPessoa;
                case TipoDeObstaculo.Veiculo:
                    return zona.VeiculoAndando ? radar.NotaCarroAndando : radar.NotaCarroParado;
                case TipoDeObstaculo.Baixo:
                    return radar.NotaObstaculoBaixo;
                default:
                    return radar.NotaParede;
            }
        }

        private static FormaDeOnda OndaDoTipo(TipoDeObstaculo tipo)
        {
            switch (tipo)
            {
                case TipoDeObstaculo.Pessoa:
                    return FormaDeOnda.Triangulo;    // macio
                case TipoDeObstaculo.Veiculo:
                    return FormaDeOnda.DenteDeSerra; // áspero, chama atenção
                default:
                    return FormaDeOnda.Quadrada;
            }
        }
    }
}

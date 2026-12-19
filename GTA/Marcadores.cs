using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace GtaAcessivel
{
    /// <summary>
    /// Recurso de marcadores e waypoint.
    ///
    /// - NumPad Mais e NumPad Menos andam pelos marcadores do mapa, do mais perto
    ///   pro mais longe, falam nome, distância e direção, marcam o waypoint em
    ///   cima e começam a seguir o marcador.
    /// - NumPad ponto, um toque: fala pra onde você está virado.
    /// - NumPad ponto, dois toques: liga ou desliga o bipe que guia até o
    ///   waypoint (ou, sem waypoint, até o marcador mais perto).
    ///
    /// O bipe sai do lado em que o alvo está e fica mais rápido quanto mais
    /// perto. Atrás de você ele fica mais grave.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Tipos de marcador que entram na lista: os que o modo história usa pra missão e objetivo.</summary>
        private static readonly BlipSprite[] SpritesDeMarcador =
        {
            BlipSprite.Standard,
            BlipSprite.BigBlip,
            BlipSprite.Objective2,
            BlipSprite.StrangersAndFreaks,
            BlipSprite.Michael,
            BlipSprite.Franklin,
            BlipSprite.Trevor,
            BlipSprite.Lester,
            BlipSprite.PersonalVehicleCar,
        };

        private const int ValidadeDaListaDeMarcadoresMs = 2000;
        private const int JanelaDoToqueDuploMs = 350;
        private const float DistanciaDeChegada = 10f;

        private enum TipoDeAlvo { Nenhum, Waypoint, Marcador }

        private readonly List<Blip> _marcadores = new List<Blip>();
        private int _indiceDoMarcador = -1;
        private int _marcadoresLidosEm;
        private bool _temListaDeMarcadores;
        private int _ultimoToqueDaDirecao;
        private bool _temToqueDaDirecao;

        private TipoDeAlvo _alvo = TipoDeAlvo.Nenhum;
        private Blip _marcadorSeguido;
        private string _nomeDoMarcadorSeguido;
        private int _proximoBipeDoAlvo;

        private readonly BipeDoAlvo _bipeDoAlvo = new BipeDoAlvo();

        /// <summary>
        /// Pra onde o jogador está indo: o marcador seguido ou, sem ele, o
        /// waypoint. Outros recursos (direção, piloto automático) usam isto.
        /// A altura (Z) pode vir 0 quando o destino é o waypoint.
        /// </summary>
        internal bool TentarObterDestino(out Vector3 destino)
        {
            if (_alvo == TipoDeAlvo.Marcador && _marcadorSeguido != null && _marcadorSeguido.Exists())
            {
                destino = _marcadorSeguido.Position;
                return true;
            }

            if (Game.IsWaypointActive)
            {
                destino = World.WaypointPosition;
                return true;
            }

            destino = Vector3.Zero;
            return false;
        }

        /// <summary>Se o bipe está guiando até algum alvo agora.</summary>
        internal bool EstaSeguindoAlvo => _alvo != TipoDeAlvo.Nenhum;

        /// <param name="passo">1 pro próximo, -1 pro anterior.</param>
        private void PercorrerMarcadores(int passo)
        {
            int agora = Environment.TickCount;
            bool listaVelha = !_temListaDeMarcadores || agora - _marcadoresLidosEm > ValidadeDaListaDeMarcadoresMs;

            if (listaVelha || !MarcadorDaListaExiste(_indiceDoMarcador))
                AtualizarListaDeMarcadores();

            if (_marcadores.Count == 0)
            {
                Fala.Pedir("Nenhum marcador no mapa.");
                return;
            }

            int total = _marcadores.Count;
            _indiceDoMarcador = _indiceDoMarcador < 0
                ? (passo > 0 ? 0 : total - 1)
                : ((_indiceDoMarcador + passo) % total + total) % total;

            Blip marcador = _marcadores[_indiceDoMarcador];
            if (!marcador.Exists())
            {
                // Sumiu entre a leitura e agora: lê de novo e começa do mais perto.
                AtualizarListaDeMarcadores();
                if (_marcadores.Count == 0)
                {
                    Fala.Pedir("Nenhum marcador no mapa.");
                    return;
                }

                total = _marcadores.Count;
                _indiceDoMarcador = 0;
                marcador = _marcadores[0];
            }

            Vector3 posicao = marcador.Position;
            string nome = NomeDoMarcador(marcador);
            World.WaypointPosition = posicao;
            SeguirMarcador(marcador, nome);

            Fala.Pedir(nome + ", " + DescreverRumo(posicao) + ". " + (_indiceDoMarcador + 1) + " de " + total + ", waypoint marcado.");
        }

        /// <summary>NumPad ponto: um toque fala a direção, dois ligam ou desligam o bipe.</summary>
        private void DirecaoERastreamento()
        {
            int agora = Environment.TickCount;
            bool toqueDuplo = _temToqueDaDirecao && agora - _ultimoToqueDaDirecao <= JanelaDoToqueDuploMs;

            if (!toqueDuplo)
            {
                _temToqueDaDirecao = true;
                _ultimoToqueDaDirecao = agora;
                Fala.Pedir("Virado para " + PontoCardeal(Game.Player.Character.ForwardVector) + ".");
                return;
            }

            // Um terceiro toque rápido conta como um toque novo, não outro duplo.
            _temToqueDaDirecao = false;
            AlternarRastreamento();
        }

        private void AlternarRastreamento()
        {
            if (_alvo != TipoDeAlvo.Nenhum)
            {
                PararDeSeguir();
                Fala.Pedir("Bipe desligado.");
                return;
            }

            if (Game.IsWaypointActive)
            {
                _alvo = TipoDeAlvo.Waypoint;
                _marcadorSeguido = null;
                _proximoBipeDoAlvo = 0;
                Fala.Pedir("Seguindo o waypoint. " + DescreverRumo(World.WaypointPosition) + ".");
                return;
            }

            AtualizarListaDeMarcadores();
            if (_marcadores.Count == 0)
            {
                Fala.Pedir("Nenhum waypoint nem marcador no mapa.");
                return;
            }

            Blip maisPerto = _marcadores[0];
            _indiceDoMarcador = 0;
            string nome = NomeDoMarcador(maisPerto);
            SeguirMarcador(maisPerto, nome);

            string texto = "Seguindo " + nome + ". " + DescreverRumo(maisPerto.Position) + ".";
            if (_marcadores.Count > 1)
                texto += " " + _marcadores.Count + " marcadores no mapa.";
            Fala.Pedir(texto);
        }

        private void SeguirMarcador(Blip marcador, string nome)
        {
            _alvo = TipoDeAlvo.Marcador;
            _marcadorSeguido = marcador;
            _nomeDoMarcadorSeguido = nome;
            _proximoBipeDoAlvo = 0;
        }

        private void PararDeSeguir()
        {
            _alvo = TipoDeAlvo.Nenhum;
            _marcadorSeguido = null;
            _nomeDoMarcadorSeguido = null;
        }

        /// <summary>Roda todo frame: confere o alvo, avisa a chegada e toca o bipe.</summary>
        private void TickMarcadores()
        {
            if (_alvo == TipoDeAlvo.Nenhum || Game.IsPaused)
                return;

            try
            {
                Ped jogador = Game.Player.Character;
                if (!jogador.Exists())
                    return;

                Vector3 destino;
                if (_alvo == TipoDeAlvo.Waypoint)
                {
                    if (!Game.IsWaypointActive)
                    {
                        PararDeSeguir();
                        Fala.Pedir("Waypoint removido. Bipe desligado.");
                        return;
                    }

                    destino = World.WaypointPosition;
                }
                else
                {
                    if (_marcadorSeguido == null || !_marcadorSeguido.Exists())
                    {
                        PararDeSeguir();
                        Fala.Pedir("O marcador sumiu do mapa. Bipe desligado.");
                        return;
                    }

                    destino = _marcadorSeguido.Position;
                }

                float distancia = Distancia2D(jogador.Position, destino);
                if (distancia <= DistanciaDeChegada)
                {
                    string onde = _alvo == TipoDeAlvo.Waypoint ? "ao waypoint" : "em " + _nomeDoMarcadorSeguido;
                    PararDeSeguir();
                    Fala.Pedir("Você chegou " + onde + ".", PrioridadeDaFala.Critica);
                    return;
                }

                int agora = Game.GameTime;
                if (agora < _proximoBipeDoAlvo)
                    return;

                // Perto bipa a cada 200 ms, a partir de 500 metros a cada 1 segundo.
                float fatorDeDistancia = Math.Min(distancia / 500f, 1f);
                _proximoBipeDoAlvo = agora + 200 + (int)(800 * fatorDeDistancia);

                LadoDoAlvo(jogador, destino, out float frente, out float direita);
                float frequencia = _alvo == TipoDeAlvo.Waypoint ? 660f : 440f;
                if (frente < 0f)
                    frequencia *= 0.75f;

                var forma = _alvo == TipoDeAlvo.Waypoint ? SignalGeneratorType.Sin : SignalGeneratorType.Triangle;
                _bipeDoAlvo.Tocar(frequencia, forma, direita);
            }
            catch (Exception ex)
            {
                PararDeSeguir();
                Log.Erro("Erro ao seguir o alvo.", ex);
                Fala.Pedir("Erro no bipe do alvo. Bipe desligado.", PrioridadeDaFala.Critica);
            }
        }

        private void EncerrarMarcadores()
        {
            _bipeDoAlvo.Dispose();
        }

        private void AtualizarListaDeMarcadores()
        {
            // Guarda o marcador atual pra continuar dele depois de reordenar.
            Blip atual = MarcadorDaListaExiste(_indiceDoMarcador) ? _marcadores[_indiceDoMarcador] : null;

            _marcadores.Clear();
            _indiceDoMarcador = -1;
            _marcadoresLidosEm = Environment.TickCount;
            _temListaDeMarcadores = true;

            Ped jogador = Game.Player.Character;
            Vector3 aqui = jogador.Position;

            foreach (Blip marcador in World.GetAllBlips(SpritesDeMarcador))
            {
                if (marcador == null || !marcador.Exists())
                    continue;

                // O marcador do próprio jogador não é destino.
                Entity dono = marcador.Entity;
                if (dono != null && dono.Handle == jogador.Handle)
                    continue;

                _marcadores.Add(marcador);
            }

            _marcadores.Sort((a, b) => Distancia2D(aqui, a.Position).CompareTo(Distancia2D(aqui, b.Position)));

            if (atual != null)
                _indiceDoMarcador = _marcadores.FindIndex(m => m.Handle == atual.Handle);
        }

        private bool MarcadorDaListaExiste(int indice)
        {
            return indice >= 0 && indice < _marcadores.Count && _marcadores[indice].Exists();
        }

        /// <summary>Nome do marcador no idioma do jogo, com a cor quando o ícone é o círculo comum.</summary>
        private static string NomeDoMarcador(Blip marcador)
        {
            string nome = null;
            try
            {
                nome = marcador.GetAppropriateName();
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra ler o nome do marcador.", ex);
            }

            if (string.IsNullOrWhiteSpace(nome))
                nome = NomePeloIcone(marcador.Sprite);

            if (marcador.Sprite == BlipSprite.Standard || marcador.Sprite == BlipSprite.BigBlip)
            {
                string cor = NomeDaCor(marcador.Color);
                if (cor != null)
                    nome += " " + cor;
            }

            return nome.Trim();
        }

        private static string NomePeloIcone(BlipSprite icone)
        {
            switch (icone)
            {
                case BlipSprite.Objective2: return "Objetivo";
                case BlipSprite.StrangersAndFreaks: return "Estranhos e Malucos";
                case BlipSprite.Michael: return "Missão do Michael";
                case BlipSprite.Franklin: return "Missão do Franklin";
                case BlipSprite.Trevor: return "Missão do Trevor";
                case BlipSprite.Lester: return "Missão do Lester";
                case BlipSprite.PersonalVehicleCar: return "Seu carro";
                default: return "Marcador";
            }
        }

        private static string NomeDaCor(BlipColor cor)
        {
            switch (cor)
            {
                case BlipColor.Yellow:
                case BlipColor.Yellow2:
                    return "amarelo";
                case BlipColor.Blue:
                    return "azul";
                case BlipColor.Green:
                    return "verde";
                case BlipColor.Red:
                    return "vermelho";
                default:
                    return null;
            }
        }

        /// <summary>"230 metros a nordeste, à direita". Distância e bússola iguais às das listas de perto.</summary>
        private static string DescreverRumo(Vector3 destino)
        {
            Ped jogador = Game.Player.Character;
            Vector3 aqui = jogador.Position;
            float distancia = Distancia2D(aqui, destino);

            LadoDoAlvo(jogador, destino, out float frente, out float direita);
            return FalarDistancia(distancia) + " " + DirecaoNaBussola(destino.X - aqui.X, destino.Y - aqui.Y)
                + ", " + LadoRelativo(frente, direita);
        }

        /// <summary>Ponto cardeal pra onde uma direção aponta, sem preposição ("nordeste"). No mapa do GTA, Y cresce pro norte e X pro leste.</summary>
        private static string PontoCardeal(Vector3 direcao)
        {
            // Graus no sentido do relógio a partir do norte.
            double graus = Math.Atan2(direcao.X, direcao.Y) * 180.0 / Math.PI;
            if (graus < 0)
                graus += 360.0;

            string[] nomes = { "norte", "nordeste", "leste", "sudeste", "sul", "sudoeste", "oeste", "noroeste" };
            int fatia = (int)Math.Floor((graus + 22.5) / 45.0) % 8;
            return nomes[fatia];
        }

        /// <summary>Onde o alvo está em relação a quem anda: à frente, à direita, atrás...</summary>
        private static string LadoRelativo(float frente, float direita)
        {
            // Graus no sentido do relógio a partir da frente do jogador.
            double graus = Math.Atan2(direita, frente) * 180.0 / Math.PI;
            double absoluto = Math.Abs(graus);
            bool paraDireita = graus > 0;

            if (absoluto <= 22.5)
                return "à frente";
            if (absoluto <= 67.5)
                return paraDireita ? "à frente pela direita" : "à frente pela esquerda";
            if (absoluto <= 112.5)
                return paraDireita ? "à direita" : "à esquerda";
            if (absoluto <= 157.5)
                return paraDireita ? "atrás pela direita" : "atrás pela esquerda";
            return "atrás";
        }

        /// <summary>
        /// Quanto o alvo está à frente e à direita do jogador, de -1 a 1.
        /// No carro, a frente do jogador é a frente do carro.
        /// </summary>
        private static void LadoDoAlvo(Ped jogador, Vector3 destino, out float frente, out float direita)
        {
            Vector3 aqui = jogador.Position;
            var paraODestino = new Vector3(destino.X - aqui.X, destino.Y - aqui.Y, 0f);
            if (paraODestino.Length() < 0.001f)
            {
                frente = 1f;
                direita = 0f;
                return;
            }

            paraODestino.Normalize();

            Vector3 adiante = jogador.ForwardVector;
            adiante.Z = 0f;
            if (adiante.Length() < 0.001f)
                adiante = new Vector3(0f, 1f, 0f);
            adiante.Normalize();

            // Girar "adiante" 90 graus no sentido do relógio, visto de cima.
            var aDireita = new Vector3(adiante.Y, -adiante.X, 0f);

            frente = Vector3.Dot(adiante, paraODestino);
            direita = Vector3.Dot(aDireita, paraODestino);
        }

        /// <summary>
        /// Toca bipes curtos de tom gerado, com lado (pan). Mantém uma saída de
        /// áudio aberta com um mixer, e cada bipe entra no mixer, então não abre
        /// e fecha o dispositivo a cada bipe.
        /// </summary>
        private sealed class BipeDoAlvo : IDisposable
        {
            private const int TaxaDeAmostragem = 44100;
            private const float Volume = 0.25f;
            private const int DuracaoMs = 90;

            private WaveOutEvent _saida;
            private MixingSampleProvider _mixer;
            private bool _falhou;

            public void Tocar(float frequencia, SignalGeneratorType forma, float lado)
            {
                if (_falhou)
                    return;

                try
                {
                    if (_saida == null)
                        Abrir();

                    var tom = new SignalGenerator(TaxaDeAmostragem, 1)
                    {
                        Frequency = frequencia,
                        Type = forma,
                        Gain = Volume,
                    };

                    var curto = new RampaDeVolume(tom, TaxaDeAmostragem * DuracaoMs / 1000);
                    var comLado = new PanningSampleProvider(curto) { Pan = Math.Max(-1f, Math.Min(1f, lado)) };
                    _mixer.AddMixerInput(comLado);
                }
                catch (Exception ex)
                {
                    // Sem placa de som ou NAudio quebrado: avisa uma vez e fica quieto.
                    _falhou = true;
                    Log.Erro("Não deu pra tocar o bipe do alvo.", ex);
                    Fala.Pedir("Não deu pra tocar o bipe do alvo. Veja o log.", PrioridadeDaFala.Critica);
                }
            }

            private void Abrir()
            {
                _mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(TaxaDeAmostragem, 2))
                {
                    ReadFully = true,
                };
                _saida = new WaveOutEvent { DesiredLatency = 100 };
                _saida.Init(_mixer);
                _saida.Play();
            }

            public void Dispose()
            {
                try
                {
                    _saida?.Stop();
                    _saida?.Dispose();
                }
                catch (Exception ex)
                {
                    Log.Erro("Falha ao fechar o áudio do bipe do alvo.", ex);
                }

                _saida = null;
                _mixer = null;
            }
        }

        /// <summary>
        /// Corta o tom num tamanho fixo e sobe e desce o volume nas pontas,
        /// pra o bipe não estalar.
        /// </summary>
        private sealed class RampaDeVolume : ISampleProvider
        {
            private readonly ISampleProvider _origem;
            private readonly int _total;
            private readonly int _rampa;
            private int _lidas;

            public RampaDeVolume(ISampleProvider origem, int amostras)
            {
                _origem = origem;
                _total = amostras;
                _rampa = Math.Max(1, origem.WaveFormat.SampleRate / 200); // 5 ms
            }

            public WaveFormat WaveFormat => _origem.WaveFormat;

            public int Read(float[] buffer, int offset, int count)
            {
                int restantes = _total - _lidas;
                if (restantes <= 0)
                    return 0;

                int lidas = _origem.Read(buffer, offset, Math.Min(count, restantes));
                for (int i = 0; i < lidas; i++)
                {
                    int posicao = _lidas + i;
                    float ganho = 1f;
                    if (posicao < _rampa)
                        ganho = posicao / (float)_rampa;
                    else if (_total - posicao < _rampa)
                        ganho = (_total - posicao) / (float)_rampa;
                    buffer[offset + i] *= ganho;
                }

                _lidas += lidas;
                return lidas;
            }
        }
    }
}

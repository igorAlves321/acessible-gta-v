using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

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
        private const float DistanciaDeChegadaNoWaypoint = 10f;

        /// <summary>
        /// Marcador tem que ser alcançado: a missão só continua dentro dele, e a 10 metros
        /// pode ter um muro no meio ou o carro pra entrar estar longe demais.
        /// </summary>
        private const float DistanciaDeChegadaNoMarcador = 4f;

        // Dois toques iguais: no radar e no assistente de direção um aviso é um toque só.
        private const float DuracaoDoBipeDoAlvo = 0.045f; // segundos
        private const float AtrasoDoSegundoToque = 0.08f;
        private const float VolumeDoBipeDoAlvo = 0.25f;

        private enum TipoDeAlvo { Nenhum, Waypoint, Marcador }

        private readonly List<Blip> _marcadores = new List<Blip>();
        private int _indiceDoMarcador = -1;
        private int _marcadoresLidosEm;
        private bool _temListaDeMarcadores;
        private readonly ToqueDuplo _toqueDaDirecao = new ToqueDuplo();

        private TipoDeAlvo _alvo = TipoDeAlvo.Nenhum;
        private static Blip _marcadorSeguido;
        private string _nomeDoMarcadorSeguido;
        private int _proximoBipeDoAlvo;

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

        /// <summary>O mesmo destino de TentarObterDestino, ou null sem destino. Pros itens dos menus.</summary>
        internal Vector3? DestinoOuNulo() => TentarObterDestino(out Vector3 destino) ? destino : (Vector3?)null;

        /// <summary>
        /// O carro em que está o alvo do marcador seguido, com outra pessoa dirigindo,
        /// ou null. Encostar num alvo desses não é chegar: ele continua andando.
        /// </summary>
        private static Vehicle CarroDoMarcadorSeguido()
        {
            if (_marcadorSeguido == null || !_marcadorSeguido.Exists())
                return null;

            Entity dono = _marcadorSeguido.Entity;
            Vehicle carro = dono is Ped pessoa && pessoa.Exists() ? Veiculos.AtualDe(pessoa) : dono as Vehicle;
            return carro != null && carro.Exists() && Veiculos.TemOutroMotorista(carro) ? carro : null;
        }

        /// <summary>Se o bipe está guiando até algum alvo agora.</summary>
        internal bool EstaSeguindoAlvo => _alvo != TipoDeAlvo.Nenhum;

        /// <param name="passo">1 pro próximo, -1 pro anterior.</param>
        private void PercorrerMarcadores(int passo)
        {
            int agora = Relogio.Agora;
            bool listaVelha = !_temListaDeMarcadores || agora - _marcadoresLidosEm > ValidadeDaListaDeMarcadoresMs;

            if (listaVelha || !MarcadorDaListaExiste(_indiceDoMarcador))
                AtualizarListaDeMarcadores();

            if (_marcadores.Count == 0)
            {
                Fala.Pedir(Texto.De("Nenhum marcador no mapa."));
                return;
            }

            int total = _marcadores.Count;
            _indiceDoMarcador = _indiceDoMarcador < 0
                ? (passo > 0 ? 0 : total - 1)
                : Numeros.AndarEmCirculo(_indiceDoMarcador, passo, total);

            Blip marcador = _marcadores[_indiceDoMarcador];
            if (!marcador.Exists())
            {
                // Sumiu entre a leitura e agora: lê de novo e começa do mais perto.
                AtualizarListaDeMarcadores();
                if (_marcadores.Count == 0)
                {
                    Fala.Pedir(Texto.De("Nenhum marcador no mapa."));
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

            Fala.Pedir(nome + ", " + DescreverRumo(posicao) + ". "
                + Texto.De("{0} de {1}, waypoint marcado.", _indiceDoMarcador + 1, total));
        }

        /// <summary>NumPad ponto: um toque fala a direção, dois ligam ou desligam o bipe.</summary>
        private void DirecaoERastreamento()
        {
            if (_toqueDaDirecao.Apertou(Relogio.Agora))
                AlternarRastreamento();
            else
                FalarDirecao();
        }

        private static void FalarDirecao() =>
            Fala.Pedir(Texto.De("Virado para {0}.", Bussola.PontoCardeal(Game.Player.Character.ForwardVector)));

        private void AlternarRastreamento()
        {
            if (_alvo != TipoDeAlvo.Nenhum)
            {
                PararDeSeguir();
                Fala.Pedir(Texto.De("Bipe desligado."));
                return;
            }

            if (Game.IsWaypointActive)
            {
                Tons.TentarDeNovo();
                _alvo = TipoDeAlvo.Waypoint;
                _marcadorSeguido = null;
                _proximoBipeDoAlvo = 0;
                Fala.Pedir(Texto.De("Seguindo o waypoint. {0}.", DescreverRumo(World.WaypointPosition)));
                return;
            }

            AtualizarListaDeMarcadores();
            if (_marcadores.Count == 0)
            {
                Fala.Pedir(Texto.De("Nenhum waypoint nem marcador no mapa."));
                return;
            }

            Blip maisPerto = _marcadores[0];
            _indiceDoMarcador = 0;
            string nome = NomeDoMarcador(maisPerto);
            SeguirMarcador(maisPerto, nome);

            string texto = Texto.De("Seguindo {0}. {1}.", nome, DescreverRumo(maisPerto.Position));
            if (_marcadores.Count > 1)
                texto += " " + Texto.De("{0} marcadores no mapa.", _marcadores.Count);
            Fala.Pedir(texto);
        }

        private void SeguirMarcador(Blip marcador, string nome)
        {
            Tons.TentarDeNovo();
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

        /// <summary>Depois do teleporte, que já falou a chegada: larga o alvo sem falar de novo.</summary>
        private void PararDeSeguirSeChegou()
        {
            if (EstaSeguindoAlvo && TentarObterDestino(out Vector3 destino)
                && Geometria.Distancia2D(Game.Player.Character.Position, destino) <= DistanciaDeChegada())
                PararDeSeguir();
        }

        /// <summary>Roda todo frame: confere o alvo, avisa a chegada e toca o bipe.</summary>
        private void TickMarcadores()
        {
            if (_alvo == TipoDeAlvo.Nenhum || Game.IsPaused || TeleporteDoJogador.EmAndamento)
                return;

            try
            {
                Ped jogador = Game.Player.Character;
                if (!jogador.Exists() || !AlvoAindaExiste(out Vector3 destino))
                    return;

                float distancia = Geometria.Distancia2D(jogador.Position, destino);
                if (distancia <= DistanciaDeChegada() && CarroDoMarcadorSeguido() == null)
                    AvisarChegada();
                else
                    BiparAlvo(jogador, destino, distancia);
            }
            catch (Exception ex)
            {
                PararDeSeguir();
                Log.Erro("Erro ao seguir o alvo.", ex);
                Fala.Pedir(Texto.De("Erro no bipe do alvo. Bipe desligado."), PrioridadeDaFala.Critica);
            }
        }

        /// <summary>Lê onde o alvo está. Se ele sumiu, para de seguir e avisa.</summary>
        private bool AlvoAindaExiste(out Vector3 destino)
        {
            destino = Vector3.Zero;

            if (_alvo == TipoDeAlvo.Waypoint)
            {
                if (Game.IsWaypointActive)
                {
                    destino = World.WaypointPosition;
                    return true;
                }

                PararDeSeguir();
                Fala.Pedir(Texto.De("Waypoint removido. Bipe desligado."));
                return false;
            }

            if (_marcadorSeguido != null && _marcadorSeguido.Exists())
            {
                destino = _marcadorSeguido.Position;
                return true;
            }

            PararDeSeguir();
            Fala.Pedir(Texto.De("O marcador sumiu do mapa. Bipe desligado."));
            return false;
        }

        private float DistanciaDeChegada() =>
            _alvo == TipoDeAlvo.Marcador ? DistanciaDeChegadaNoMarcador : DistanciaDeChegadaNoWaypoint;

        private void AvisarChegada()
        {
            string chegou = _alvo == TipoDeAlvo.Waypoint
                ? Texto.De("Você chegou ao waypoint.")
                : Texto.De("Você chegou em {0}.", _nomeDoMarcadorSeguido);
            PararDeSeguir();
            Fala.Pedir(chegou, PrioridadeDaFala.Critica);
        }

        /// <summary>Bipa do lado do alvo: mais rápido quanto mais perto, mais grave se ele está atrás.</summary>
        private void BiparAlvo(Ped jogador, Vector3 destino, float distancia)
        {
            int agora = Game.GameTime;
            if (agora < _proximoBipeDoAlvo || agora - _ultimoBipe < IntervaloMinimoEntreBipes)
                return;

            // Perto bipa a cada 200 ms, a partir de 500 metros a cada 1 segundo.
            float fatorDeDistancia = Math.Min(distancia / 500f, 1f);
            _proximoBipeDoAlvo = agora + 200 + (int)(800 * fatorDeDistancia);

            Geometria.LadoDoAlvo(jogador, destino, out float frente, out float direita);
            bool ehWaypoint = _alvo == TipoDeAlvo.Waypoint;
            float nota = ehWaypoint ? 660f : 440f;

            var tom = new Tom
            {
                Frequencia = frente < 0f ? nota * 0.75f : nota,
                Duracao = DuracaoDoBipeDoAlvo,
                Volume = VolumeDoBipeDoAlvo,
                Lado = direita,
                Onda = ehWaypoint ? FormaDeOnda.Seno : FormaDeOnda.Triangulo,
            };
            Tons.Tocar(tom);
            tom.Atraso = AtrasoDoSegundoToque;
            Tons.Tocar(tom);

            // O radar e os inimigos esperam o fim dos dois toques.
            _ultimoBipe = agora + (int)((AtrasoDoSegundoToque + DuracaoDoBipeDoAlvo) * 1000f);
        }

        private void AtualizarListaDeMarcadores()
        {
            // Guarda o marcador atual pra continuar dele depois de reordenar.
            Blip atual = MarcadorDaListaExiste(_indiceDoMarcador) ? _marcadores[_indiceDoMarcador] : null;

            _marcadores.Clear();
            _indiceDoMarcador = -1;
            _marcadoresLidosEm = Relogio.Agora;
            _temListaDeMarcadores = true;

            _marcadores.AddRange(LerMarcadoresPorDistancia());

            if (atual != null)
                _indiceDoMarcador = _marcadores.FindIndex(m => m.Handle == atual.Handle);
        }

        /// <summary>O marcador que o bipe segue ou, sem ele, o mais perto. Null se o mapa não tem nenhum.</summary>
        private static Blip MarcadorSeguidoOuMaisPerto()
        {
            if (_marcadorSeguido != null && _marcadorSeguido.Exists())
                return _marcadorSeguido;

            List<Blip> marcadores = LerMarcadoresPorDistancia();
            return marcadores.Count == 0 ? null : marcadores[0];
        }

        private static List<Blip> LerMarcadoresPorDistancia()
        {
            var marcadores = new List<Blip>();
            Ped jogador = Game.Player.Character;
            Vector3 aqui = jogador.Position;

            foreach (Blip marcador in World.GetAllBlips(SpritesDeMarcador))
            {
                if (marcador == null || !marcador.Exists())
                    continue;

                // A lista do Script Hook V .NET traz também os marcadores que o jogo
                // escondeu do mapa: quem enxerga não vê, então o mod não fala. Os que só
                // aparecem no minimapa ficam: quem enxerga vê eles lá.
                if (ExibicaoDoMarcador.Escondido(marcador) || marcador.Alpha == 0)
                    continue;

                // O marcador do próprio jogador não é destino.
                Entity dono = marcador.Entity;
                if (dono != null && dono.Handle == jogador.Handle)
                    continue;

                marcadores.Add(marcador);
            }

            marcadores.Sort((a, b) => Geometria.Distancia2D(aqui, a.Position)
                .CompareTo(Geometria.Distancia2D(aqui, b.Position)));

            return marcadores;
        }

        private bool MarcadorDaListaExiste(int indice)
        {
            return indice >= 0 && indice < _marcadores.Count && _marcadores[indice].Exists();
        }

        /// <summary>
        /// Nome do marcador. Num marcador preso a uma pessoa ou veículo, o nome de quem
        /// ou do que está nele ("Lamar", "Rapid GT"), o mesmo que o rumo do objetivo fala.
        /// Nos outros, o nome no idioma do jogo, com a cor quando o ícone é o círculo comum.
        /// </summary>
        internal static string NomeDoMarcador(Blip marcador)
        {
            string doDono = NomeDoDono(marcador);
            if (doDono != null)
                return doDono;

            string nome = null;
            try
            {
                string doJogo = marcador.GetAppropriateName();
                nome = string.IsNullOrWhiteSpace(doJogo) ? null : Idioma.DoMarcador(doJogo.Trim());
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra ler o nome do marcador.", ex);
            }

            if (string.IsNullOrWhiteSpace(nome))
                nome = NomePeloIcone(marcador.Sprite);

            if (marcador.Sprite == BlipSprite.Standard || marcador.Sprite == BlipSprite.BigBlip)
                nome = ComACor(nome, marcador.Color);

            return nome.Trim();
        }

        /// <summary>"Lamar", "Sultan", ou null se o marcador não está numa pessoa nem num veículo.</summary>
        private static string NomeDoDono(Blip marcador)
        {
            Entity dono = marcador.Entity;
            if (dono is Ped pessoa && pessoa.Exists())
                return NomeDePessoa.De(pessoa);
            if (dono is Vehicle veiculo && veiculo.Exists())
                return Veiculos.Nome(veiculo);
            return null;
        }

        private static string NomePeloIcone(BlipSprite icone)
        {
            switch (icone)
            {
                case BlipSprite.Objective2: return Texto.De("Objetivo");
                case BlipSprite.StrangersAndFreaks: return Texto.De("Estranhos e Malucos");
                case BlipSprite.Michael: return Texto.De("Missão do Michael");
                case BlipSprite.Franklin: return Texto.De("Missão do Franklin");
                case BlipSprite.Trevor: return Texto.De("Missão do Trevor");
                case BlipSprite.Lester: return Texto.De("Missão do Lester");
                case BlipSprite.PersonalVehicleCar: return Texto.De("Seu carro");
                default: return Texto.De("Marcador");
            }
        }

        private static string ComACor(string nome, BlipColor cor)
        {
            switch (cor)
            {
                case BlipColor.Yellow:
                case BlipColor.Yellow2:
                    return Texto.De("{0} amarelo", nome);
                case BlipColor.Blue:
                    return Texto.De("{0} azul", nome);
                case BlipColor.Green:
                    return Texto.De("{0} verde", nome);
                case BlipColor.Red:
                    return Texto.De("{0} vermelho", nome);
                default:
                    return nome;
            }
        }

        /// <summary>"230 metros a nordeste, à direita". Distância e bússola iguais às das listas de perto.</summary>
        internal static string DescreverRumo(Vector3 destino)
        {
            Ped jogador = Game.Player.Character;
            Vector3 aqui = jogador.Position;

            Geometria.LadoDoAlvo(jogador, destino, out float frente, out float direita);
            return TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(aqui, destino))
                + " " + Bussola.Direcao(destino - aqui)
                + ", " + Bussola.LadoRelativo(frente, direita);
        }
    }
}

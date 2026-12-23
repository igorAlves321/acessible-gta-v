using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Os sons estão no BipeDoAlvo. Num lugar, o bipe desliga quando você chega. Numa
    /// pessoa a pé, ele só cala enquanto você está junto dela, e volta se ela se afasta.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Tipos de marcador que entram na lista: os que o modo história usa pra missão e objetivo.</summary>
        private static readonly BlipSprite[] SpritesDeMarcador = new[]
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
        }.Union(IconesDaHistoria.Todos).ToArray();

        private const int ValidadeDaListaDeMarcadoresMs = 2000;
        private const float DistanciaDeChegadaNoWaypoint = 10f;

        /// <summary>
        /// Marcador tem que ser alcançado: a missão só continua dentro dele, e a 10 metros
        /// pode ter um muro no meio ou o carro pra entrar estar longe demais.
        /// </summary>
        private const float DistanciaDeChegadaNoMarcador = 4f;

        /// <summary>Junto da pessoa, o bipe só volta quando ela passa disto: perto do limite, ele ficaria ligando e desligando.</summary>
        private const float DistanciaPraVoltarABipar = 6f;

        /// <summary>O radar e os inimigos esperam a batida do sininho, não ele sumir.</summary>
        private const int BatidaDoSininhoMs = 40;

        /// <summary>Até essa distância, o waypoint ainda é o que o mod pôs no marcador.</summary>
        private const float MesmoWaypoint = 5f;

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

        /// <summary>O veículo de que já foi dito que tem parede no meio.</summary>
        private int _avisouDaParede;

        private bool _juntoDaPessoa;
        private bool _jaChegouNaPessoa;

        /// <summary>O que o jogador seguia quando desligou o bipe, pra dois toques voltarem pra ele.</summary>
        private Blip _ultimoMarcador;
        private string _nomeDoUltimoMarcador;
        private Vector3 _waypointDoMarcador;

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
        private static Vehicle CarroDoMarcadorSeguido() => CarroDoMarcador(_marcadorSeguido);

        private static Vehicle CarroDoMarcador(Blip marcador)
        {
            if (marcador == null || !marcador.Exists())
                return null;

            Entity dono = marcador.Entity;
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
            _waypointDoMarcador = posicao;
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
                Blip seguido = _marcadorSeguido;
                string nomeDoSeguido = _nomeDoMarcadorSeguido;
                PararDeSeguir();
                _ultimoMarcador = seguido;
                _nomeDoUltimoMarcador = nomeDoSeguido;
                Fala.Pedir(Texto.De("Bipe desligado."));
                return;
            }

            if (UltimoMarcadorAindaVale())
            {
                SeguirMarcador(_ultimoMarcador, _nomeDoUltimoMarcador);
                Fala.Pedir(Texto.De("Seguindo {0}. {1}.", _nomeDoMarcadorSeguido, DescreverRumo(_marcadorSeguido.Position)));
                return;
            }

            if (Game.IsWaypointActive)
            {
                SeguirWaypoint();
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

        /// <summary>O último marcador ainda está no mapa, e o jogador não marcou outro waypoint depois dele?</summary>
        private bool UltimoMarcadorAindaVale() =>
            _ultimoMarcador != null && _ultimoMarcador.Exists()
            && (!Game.IsWaypointActive
                || Geometria.Distancia2D(World.WaypointPosition, _waypointDoMarcador) <= MesmoWaypoint);

        private void SeguirMarcador(Blip marcador, string nome)
        {
            EsquecerChegadaNaPessoa();
            Tons.TentarDeNovo();
            _bipeEhDoObjetivo = false;
            _alvo = TipoDeAlvo.Marcador;
            _marcadorSeguido = marcador;
            _nomeDoMarcadorSeguido = nome;
            _proximoBipeDoAlvo = 0;
        }

        private void PararDeSeguir()
        {
            _alvo = TipoDeAlvo.Nenhum;
            _bipeEhDoObjetivo = false;
            _marcadorSeguido = null;
            _nomeDoMarcadorSeguido = null;
            _ultimoMarcador = null;
            _nomeDoUltimoMarcador = null;
            EsquecerChegadaNaPessoa();
        }

        private void EsquecerChegadaNaPessoa()
        {
            _juntoDaPessoa = false;
            _jaChegouNaPessoa = false;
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
                bool chegou = distancia <= DistanciaDeChegada() && CarroDoMarcadorSeguido() == null
                    && !VeiculoAtrasDaParede(jogador);
                if (SeguindoPessoaAPe(jogador))
                    AcompanharPessoa(jogador, destino, distancia, chegou);
                else if (chegou)
                    AvisarChegada();
                else
                    BiparAlvo(jogador, destino);
            }
            catch (Exception ex)
            {
                PararDeSeguir();
                Log.Erro("Erro ao seguir o alvo.", ex);
                Fala.Pedir(Texto.De("Erro no bipe do alvo. Bipe desligado."), PrioridadeDaFala.Critica);
            }
        }

        /// <summary>Do outro lado da parede da garagem, o carro está perto mas não dá pra entrar: não é chegar.</summary>
        private bool VeiculoAtrasDaParede(Ped jogador)
        {
            if (jogador.IsInVehicle() || !(_marcadorSeguido?.Entity is Vehicle veiculo) || !veiculo.Exists()
                || !PortaoDaGaragem.TemParedeAte(jogador, veiculo))
                return false;

            if (_avisouDaParede != veiculo.Handle)
            {
                _avisouDaParede = veiculo.Handle;
                Fala.Pedir(Texto.De("{0} está do outro lado da parede. Ligue o piloto automático, que ele dá a volta e entra.",
                    _nomeDoMarcadorSeguido), PrioridadeDaFala.Importante);
            }

            return true;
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

                // O jogo apaga o waypoint um pouco antes da chegada.
                bool perto = _waypointVisto != null && EstaPertoDe(_waypointVisto.Value);
                PararDeSeguir();
                Fala.Pedir(perto
                    ? Texto.De("Você está perto do waypoint. Bipe desligado.")
                    : Texto.De("Waypoint removido. Bipe desligado."));
                return false;
            }

            if (_marcadorSeguido != null && _marcadorSeguido.Exists())
            {
                destino = _marcadorSeguido.Position;
                return true;
            }

            bool eraDoObjetivo = _bipeEhDoObjetivo;
            PararDeSeguir();
            if (eraDoObjetivo)
            {
                // Quase sempre é o passo cumprido: o jogador não ligou o bipe, então só interessa o próximo.
                ProcurarProximoDoObjetivo();
                return false;
            }

            Fala.Pedir(Texto.De("O marcador sumiu do mapa. Bipe desligado."));
            return false;
        }

        private float DistanciaDeChegada() =>
            _alvo == TipoDeAlvo.Marcador ? DistanciaDeChegadaNoMarcador : DistanciaDeChegadaNoWaypoint;

        /// <summary>
        /// Os dois a pé: a pessoa anda, então chegar nela não é o fim. No carro é: entrar no
        /// carro com ela, ou parar ao lado, termina, e o destino volta a ser o waypoint.
        /// </summary>
        private static bool SeguindoPessoaAPe(Ped jogador) =>
            _marcadorSeguido?.Entity is Ped pessoa && pessoa.Exists()
            && !pessoa.IsInVehicle() && !jogador.IsInVehicle();

        /// <summary>Cala junto da pessoa e volta a bipar quando ela se afasta. O nome é dito só na primeira chegada.</summary>
        private void AcompanharPessoa(Ped jogador, Vector3 destino, float distancia, bool chegou)
        {
            if (_juntoDaPessoa && distancia <= DistanciaPraVoltarABipar)
                return;

            _juntoDaPessoa = chegou;
            if (!chegou)
            {
                BiparAlvo(jogador, destino);
                return;
            }

            BipeDoAlvo.TocarChegada();
            if (_jaChegouNaPessoa)
                return;

            _jaChegouNaPessoa = true;
            Fala.Pedir(Texto.De("Você chegou em {0}.", _nomeDoMarcadorSeguido), PrioridadeDaFala.Critica);
        }

        private void AvisarChegada()
        {
            bool jaAvisou = _jaChegouNaPessoa;
            string chegou = _alvo == TipoDeAlvo.Waypoint
                ? Texto.De("Você chegou ao waypoint.")
                : Texto.De("Você chegou em {0}.", _nomeDoMarcadorSeguido);
            if (_bipeEhDoObjetivo)
                _objetivoAlcancado = _marcadorSeguido;
            PararDeSeguir();
            if (jaAvisou)
                return;

            BipeDoAlvo.TocarChegada();
            Fala.Pedir(chegou, PrioridadeDaFala.Critica);
        }

        private void BiparAlvo(Ped jogador, Vector3 destino)
        {
            int agora = Game.GameTime;
            if (agora < _proximoBipeDoAlvo || agora - _ultimoBipe < IntervaloMinimoEntreBipes)
                return;

            Vector3 aqui = jogador.Position;
            float distancia = BipeDoAlvo.Distancia(aqui, destino);
            _proximoBipeDoAlvo = agora + BipeDoAlvo.IntervaloMs(distancia);

            // A pé, W leva pra onde a câmera olha: com o som no meio, é só andar pra frente.
            Vector3 adiante = jogador.IsInVehicle() ? jogador.ForwardVector : GameplayCamera.Direction;
            Geometria.LadoDoAlvo(aqui, adiante, destino, out float frente, out float direita);
            BipeDoAlvo.Tocar(distancia, frente < 0f, direita);
            _ultimoBipe = agora + BatidaDoSininhoMs;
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

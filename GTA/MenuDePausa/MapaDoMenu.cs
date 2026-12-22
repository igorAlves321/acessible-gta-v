using System;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O mapa do menu de pausa: o que está embaixo do cursor quando ele para, e o
    /// destino marcado ou tirado.
    /// </summary>
    internal sealed class MapaDoMenu
    {
        private const int EsperaDoCursorMs = 350;
        private const float PassoDoCursor = 1f;       // metros num frame
        private const float AndouOBastante = 5f;      // metros desde a última fala
        private const float EmCimaDoJogador = 15f;    // metros
        private const float EmCimaDoMarcador = 3f;    // metros
        private const float AlcanceDoMarcador = 300f; // metros
        private const float MudouODestino = 1f;       // metros
        private const int IconeDoDestino = 8;
        private const string BairroDoMar = "OCEANA";

        private readonly CursorDoMapa _cursorDoJogo = new CursorDoMapa();
        private bool _dentro;
        private bool _avisouSemCursor;
        private bool _falouOCursor;
        private bool _numaCasa;
        private bool _naPlanta;
        private bool _trocaApertada;
        private Vector3 _cursor;
        private Vector3 _falado;
        private int _parouEm;
        private Vector3? _destino;

        public static string OndeOJogadorEsta() =>
            Texto.De("Você está em {0}", ModPrincipal.DescreverLugar(Game.Player.Character.Position));

        /// <summary>True se o jogo precisa do tempo andando pra mover o mapa agora.</summary>
        public bool PrecisaDoTempo(int agora) => _dentro && _cursorDoJogo.Mexendo(agora);

        /// <summary>A seta pulou de marcador: fala mesmo que o novo esteja no mesmo lugar.</summary>
        public void PulouDeMarcador(int agora)
        {
            _falouOCursor = false;

            // O cursor ainda está no marcador de antes: espera ele chegar no novo.
            _parouEm = agora;
        }

        /// <summary>True se o jogador estava dentro do mapa.</summary>
        public bool Sair()
        {
            bool estava = _dentro;
            _dentro = false;
            return estava;
        }

        /// <summary>Chame a cada tick com o jogador dentro do mapa.</summary>
        public string Atualizar(int agora)
        {
            if (!_dentro)
            {
                _dentro = true;
                _avisouSemCursor = _falouOCursor = false;
                _cursor = Vector3.Zero;
                _parouEm = agora;
                _destino = Destino();
                _cursorDoJogo.Conferir();

                // O cursor começa no jogador, e a aba já disse onde ele está.
                _falado = _cursorDoJogo.Posicao() ?? Vector3.Zero;
                _falouOCursor = true;
                _numaCasa = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, Game.Player.Character.Handle) != 0;
                _naPlanta = _numaCasa;
                return ComoUsar();
            }

            return LerTrocaDeMapa() ?? LerDestino() ?? LerCursor(agora);
        }

        /// <summary>Dentro de uma casa o jogo abre a planta dela, e ali não dá pra marcar destino.</summary>
        private string ComoUsar()
        {
            if (!_naPlanta && !ControlesDoJogador.NoTecladoEMouse())
                return Texto.De("Mapa da cidade. O analógico esquerdo move o cursor, e A marca o destino.");

            return !_naPlanta
                ? Texto.De("Mapa da cidade. As setas pulam pelos marcadores, e Enter marca o destino.")
                : Texto.De("Planta da casa. As setas pulam pelos marcadores. Caps Lock abre o mapa da cidade, onde dá pra marcar destino.");
        }

        /// <summary>O jogo não diz qual dos dois mapas está na tela, então o mod acompanha a tecla.</summary>
        private string LerTrocaDeMapa()
        {
            bool apertada = Game.IsKeyPressed(Keys.CapsLock);
            bool apertouAgora = apertada && !_trocaApertada;
            _trocaApertada = apertada;
            if (!_numaCasa || !apertouAgora)
                return null;

            _naPlanta = !_naPlanta;
            return ComoUsar();
        }

        private string LerDestino()
        {
            Vector3? antes = _destino;
            _destino = Destino();

            if (_destino == null)
                return antes == null ? null : Texto.De("Destino tirado.");
            if (antes != null && Geometria.Distancia2D(antes.Value, _destino.Value) < MudouODestino)
                return null;

            return Texto.De("Destino marcado: {0}.", Lugar(_destino.Value));
        }

        private string LerCursor(int agora)
        {
            Vector3? lido = _cursorDoJogo.Posicao();
            if (lido == null)
                return AvisarSemCursor();

            Vector3 cursor = lido.Value;
            if (Geometria.Distancia2D(cursor, _cursor) > PassoDoCursor)
            {
                _cursor = cursor;
                _parouEm = agora;
                return null;
            }

            if (agora - _parouEm < EsperaDoCursorMs)
                return null;
            if (_falouOCursor && Geometria.Distancia2D(cursor, _falado) < AndouOBastante)
                return null;

            _falouOCursor = true;
            _falado = cursor;
            return Descrever(cursor);
        }

        private string AvisarSemCursor()
        {
            if (_avisouSemCursor)
                return null;

            _avisouSemCursor = true;
            return Texto.De("Mapa aberto, mas não consigo ler onde está o cursor.");
        }

        private static string Descrever(Vector3 cursor)
        {
            Vector3 jogador = Game.Player.Character.Position;
            string rumo = Geometria.Distancia2D(jogador, cursor) < EmCimaDoJogador
                ? Texto.De("onde você está")
                : Texto.De("{0} {1} de você", Distancia(jogador, cursor), Bussola.Direcao(cursor - jogador));

            string lugar = Lugar(cursor) + ", " + rumo + ".";
            Blip marcador = MaisPerto(cursor);
            if (marcador == null)
                return lugar;

            // Quem pula com as setas quer ouvir primeiro em que marcador caiu.
            string nome = ModPrincipal.NomeDoMarcador(marcador);
            Vector3 posicao = marcador.Position;
            return Geometria.Distancia2D(cursor, posicao) < EmCimaDoMarcador
                ? nome + ". " + lugar
                : lugar + " " + Texto.De("Marcador perto: {0}, {1} {2} do cursor.",
                    nome, Distancia(cursor, posicao), Bussola.Direcao(posicao - cursor));
        }

        /// <summary>Passa por todos os marcadores do mapa: só com o cursor parado.</summary>
        private static Blip MaisPerto(Vector3 cursor)
        {
            Blip melhor = null;
            float menor = AlcanceDoMarcador;
            int jogador = Function.Call<int>(Hash.GET_MAIN_PLAYER_BLIP_ID);

            foreach (Blip marcador in World.GetAllBlips())
            {
                if (marcador == null || !marcador.Exists() || marcador.Handle == jogador
                    || (int)marcador.Sprite == IconeDoDestino
                    || !ExibicaoDoMarcador.NoMapaGrande(marcador))
                    continue;

                float distancia = Geometria.Distancia2D(cursor, marcador.Position);
                if (distancia >= menor)
                    continue;

                menor = distancia;
                melhor = marcador;
            }

            return melhor;
        }

        private static string Lugar(Vector3 ponto)
        {
            // O cursor não tem altura, e a rua mais perto é procurada em três dimensões.
            var noChao = new Vector3(ponto.X, ponto.Y, Math.Max(0f, Relevo.MaisBaixoEm(ponto)));

            // No mar a rua mais perto pode estar a quilômetros.
            string zona = Function.Call<string>(Hash.GET_NAME_OF_ZONE, noChao.X, noChao.Y, noChao.Z);
            return zona == BairroDoMar ? ModPrincipal.NomeDoBairro(noChao) : ModPrincipal.DescreverLugar(noChao);
        }

        private static string Distancia(Vector3 de, Vector3 ate) =>
            TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(de, ate));

        private static Vector3? Destino() => Game.IsWaypointActive ? World.WaypointPosition : (Vector3?)null;
    }
}

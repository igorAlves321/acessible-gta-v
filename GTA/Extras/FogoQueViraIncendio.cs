using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Percebe um fogo de verdade perto do jogador, que o mod não acendeu (um
    /// molotov, um carro pegando fogo, uma explosão), e acha o mato do lado dele
    /// onde esse fogo pode virar um incêndio no mato. Não acende nada: quem
    /// acende e espalha é o IncendiosFlorestais.
    /// </summary>
    public sealed class FogoQueViraIncendio
    {
        /// <summary>Até onde, em metros, um fogo pode virar incêndio.</summary>
        private const float Alcance = 150f;

        /// <summary>O fogo precisa durar isso: o clarão de uma explosão some antes.</summary>
        private const int FogoQueDuraMs = 3000;

        // Onde procurar mato em volta do fogo: anéis de 3 em 3 metros, até 12.
        private const float PassoDaProcura = 3f;
        private const float RaioDaProcura = 12f;
        private const int PontosPorAnel = 8;

        /// <summary>O incêndio nunca nasce mais perto do jogador que isso, em metros.</summary>
        private const float LongeDoJogador = 8f;

        // Um fogo sem mato em volta não é procurado de novo logo: a procura pergunta muito ao jogo.
        private const float MesmoFogo = 20f;
        private const int EsperaPeloMesmoFogoMs = 60000;

        private readonly Persistencia _fogoDurando = new Persistencia();
        private Vector3 _ignorado;
        private float _raioIgnorado;
        private int _ignoradoAte;
        private bool _temIgnorado;

        /// <summary>True se um fogo de agora pegou num lugar de mato. O ponto de começo vem em <paramref name="chao"/>.</summary>
        public bool Pegou(Ped jogador, int agora, out Vector3 chao)
        {
            chao = Vector3.Zero;
            FogoAchado fogo = LeitorDeFogo.Procurar(jogador, Alcance);
            if (!_fogoDurando.Durou(fogo != null, agora, FogoQueDuraMs) || Ignorado(fogo.Posicao, agora))
                return false;

            if (AcharMato(fogo.Posicao, jogador.Position, out chao))
                return true;

            IgnorarEmVolta(fogo.Posicao, MesmoFogo, agora);
            Log.Info("Fogo a " + (int)fogo.Distancia + " m sem mato em volta: não virou incêndio.");
            return false;
        }

        public void Zerar()
        {
            _fogoDurando.Zerar();
            _temIgnorado = false;
        }

        /// <summary>Por um minuto, fogo a até <paramref name="raio"/> metros do ponto não vira incêndio.</summary>
        public void IgnorarEmVolta(Vector3 ponto, float raio, int agora)
        {
            _ignorado = ponto;
            _raioIgnorado = raio;
            _ignoradoAte = agora + EsperaPeloMesmoFogoMs;
            _temIgnorado = true;
            _fogoDurando.Zerar();
        }

        private bool Ignorado(Vector3 fogo, int agora)
        {
            return _temIgnorado && agora < _ignoradoAte
                && Geometria.Distancia2D(fogo, _ignorado) <= _raioIgnorado;
        }

        private static bool AcharMato(Vector3 fogo, Vector3 jogador, out Vector3 chao)
        {
            foreach (Vector3 ponto in Geometria.PontosEmVolta(fogo, PassoDaProcura, RaioDaProcura, PontosPorAnel))
            {
                if (Geometria.Distancia2D(ponto, jogador) >= LongeDoJogador && LugarDeIncendio.TentarChao(ponto, out chao))
                    return true;
            }

            chao = Vector3.Zero;
            return false;
        }
    }
}

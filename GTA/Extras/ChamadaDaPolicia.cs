using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Chama viaturas de verdade pro tumulto, pelo despacho do próprio jogo. O
    /// ponto da chamada fica perto das brigas, mas nunca em cima do jogador: a
    /// sirene chega por perto, e ninguém estaciona no colo de quem não enxerga.
    /// </summary>
    public sealed class ChamadaDaPolicia
    {
        // Tipo 7 do despacho do jogo (DT_PoliceVehicleRequest, na lista da doc de
        // ENABLE_DISPATCH_SERVICE do citizenfx/natives): viatura pedida pra um lugar.
        // O tipo 1 (DT_PoliceAutomobile) é o da perseguição a quem tem estrela, e o
        // tumulto não tem procurado: a polícia vem pela briga, não atrás de alguém.
        private const int PedidoDeViatura = 7;

        private const float RaioDaChamada = 3f;
        private const float MaisPertoDoJogador = 30f;
        private const float DistanciaQuandoAsBrigasEstaoColadas = 40f;

        /// <summary>Depois que a chamada acaba, o jogo ainda manda o que já vinha; espera antes de chamar de novo.</summary>
        private const int EsperaEntreChamadasMs = 60000;

        private int _incidente;
        private int? _acabouEm;

        /// <summary>Onde a polícia foi chamada.</summary>
        public Vector3 Ponto { get; private set; }

        public bool Ativa => _incidente != 0 && Function.Call<bool>(Hash.IS_INCIDENT_VALID, _incidente);

        /// <summary>Se dá pra chamar agora: sem chamada valendo e fora da espera.</summary>
        public bool PodeChamar(int agora)
        {
            if (_incidente != 0 && !Ativa)
            {
                _incidente = 0;
                _acabouEm = agora;
            }

            return _incidente == 0 && (_acabouEm == null || agora - _acabouEm.Value >= EsperaEntreChamadasMs);
        }

        /// <summary>Chama as viaturas pra perto da briga. False se o jogo recusou; aí espera o intervalo pra tentar de novo.</summary>
        /// <param name="unidades">Quantas o jogo manda; sobe com a fase.</param>
        public bool Chamar(Ped jogador, Vector3 briga, int unidades, int agora)
        {
            Vector3 ponto = PontoLongeDoJogador(jogador, briga);
            var saida = new OutputArgument();
            bool aceitou = Function.Call<bool>(Hash.CREATE_INCIDENT, PedidoDeViatura,
                ponto.X, ponto.Y, ponto.Z, unidades, RaioDaChamada, saida, 0, 0);
            int incidente = aceitou ? saida.GetResult<int>() : 0;
            if (incidente == 0)
            {
                _acabouEm = agora;
                Log.Info("Tumulto: o jogo recusou a chamada da polícia.");
                return false;
            }

            _incidente = incidente;
            Ponto = ponto;
            Log.Info("Tumulto: polícia chamada, " + unidades + " unidades.");
            return true;
        }

        public void Cancelar()
        {
            if (Ativa)
                Function.Call(Hash.DELETE_INCIDENT, _incidente);
            _incidente = 0;
            _acabouEm = null;
        }

        /// <summary>A briga mesmo, se ela já está longe; senão, um ponto na direção dela, a uns 40 metros.</summary>
        private static Vector3 PontoLongeDoJogador(Ped jogador, Vector3 briga)
        {
            Vector3 eu = jogador.Position;
            if (Geometria.Distancia2D(eu, briga) >= MaisPertoDoJogador)
                return NaRua(briga, eu);

            Vector3 direcao = Geometria.SemAltura(briga - eu);
            direcao = direcao.Length() < 1f ? Geometria.DirecaoNoChao(jogador.ForwardVector) : Geometria.DirecaoNoChao(direcao);
            return NaRua(eu + direcao * DistanciaQuandoAsBrigasEstaoColadas, eu);
        }

        /// <summary>Viatura chega pela rua; se a rua mais perto cair em cima do jogador, fica o ponto de antes.</summary>
        private static Vector3 NaRua(Vector3 ponto, Vector3 jogador)
        {
            if (Terreno.TentarRua(ponto, true, out Vector3 rua, out _)
                && Geometria.Distancia2D(rua, jogador) >= MaisPertoDoJogador)
                return rua;
            return ponto;
        }
    }
}

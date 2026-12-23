using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Acha perto do jogador um lugar de onde o tiro chega num inimigo. Testa pontos em roda,
    /// do mais perto pro mais longe, poucos por frame porque cada raio custa.
    ///
    /// Uso: Comecar(), depois Andar() a cada frame até dar true, e Lugar.
    /// </summary>
    internal sealed class BuscaDePosicaoDeTiro
    {
        private static readonly float[] Raios = { 2.5f, 4f, 6f, 8.5f, 11f }; // metros
        private const int Direcoes = 12;
        private const int PontosPorFrame = 2;
        private const int InimigosPraTestar = 3;

        /// <summary>Mais perto que isso do inimigo é se entregar.</summary>
        private const float LongeDoInimigoM = 8f;

        /// <summary>Mais que isso é outro andar ou um buraco.</summary>
        private const float DegrauMaximoM = 1.5f;

        /// <summary>O piloto para um pouco antes do ponto: dali o inimigo também tem que aparecer.</summary>
        private const float FolgaDaChegadaM = 1.2f;

        private const float AlturaDoOmbroM = 1.45f;
        private const float AcimaPraAcharOChaoM = 1f;

        private readonly Queue<Vector3> _pontos = new Queue<Vector3>();
        private List<Ped> _inimigos = new List<Ped>();
        private Ped _jogador;
        private float _pes;

        public bool Ativa { get; private set; }

        /// <summary>O lugar achado, ou null se de nenhum dá pra acertar.</summary>
        public Vector3? Lugar { get; private set; }

        public void Comecar(Ped jogador, IEnumerable<Ped> inimigos)
        {
            _jogador = jogador;
            _inimigos = inimigos.Take(InimigosPraTestar).ToList();
            _pes = Corpo.AlturaDosPes(jogador);
            _pontos.Clear();
            Lugar = null;
            Ativa = true;

            foreach (float raio in Raios)
            {
                for (int i = 0; i < Direcoes; i++)
                {
                    double angulo = 2.0 * Math.PI * i / Direcoes;
                    _pontos.Enqueue(new Vector3(jogador.Position.X + raio * (float)Math.Cos(angulo),
                        jogador.Position.Y + raio * (float)Math.Sin(angulo), _pes));
                }
            }
        }

        public void Cancelar() => Ativa = false;

        /// <summary>True quando a busca acabou, com ou sem lugar.</summary>
        public bool Andar()
        {
            _inimigos.RemoveAll(inimigo => inimigo.IsDead);
            for (int i = 0; i < PontosPorFrame && _pontos.Count > 0; i++)
            {
                if (!TentarLugar(_pontos.Dequeue(), out Vector3 lugar))
                    continue;

                Lugar = lugar;
                Ativa = false;
                return true;
            }

            Ativa = _pontos.Count > 0;
            return !Ativa;
        }

        private bool TentarLugar(Vector3 ponto, out Vector3 lugar)
        {
            lugar = ponto;
            if (_inimigos.Exists(inimigo => Geometria.Distancia2D(ponto, inimigo.Position) < LongeDoInimigoM))
                return false;
            if (!Terreno.TentarChao(ponto + Vector3.WorldUp * AcimaPraAcharOChaoM, out float chao)
                || Math.Abs(chao - _pes) > DegrauMaximoM)
                return false;

            lugar.Z = chao;
            Vector3 ombro = lugar + Vector3.WorldUp * AlturaDoOmbroM;

            Vector3 poucoAntes = ombro - Geometria.DirecaoNoChao(lugar - _jogador.Position) * FolgaDaChegadaM;

            // Em linha reta até lá: assim não cai do outro lado de uma parede.
            return Livre(Corpo.Peito(_jogador), ombro, null)
                && _inimigos.Exists(inimigo => Acerta(ombro, inimigo) && Acerta(poucoAntes, inimigo));
        }

        private bool Acerta(Vector3 de, Ped inimigo) => Livre(de, inimigo.Bones[Bone.SkelHead].Position, inimigo);

        /// <param name="alvo">O veículo em que ele está não conta como parede.</param>
        private bool Livre(Vector3 de, Vector3 ate, Ped alvo)
        {
            RaycastResult raio = World.Raycast(de, ate, BuscaDeCobertura.Camadas, _jogador);
            return !raio.DidHit || (alvo != null && raio.HitEntity != null && raio.HitEntity == Veiculos.AtualDe(alvo));
        }
    }
}

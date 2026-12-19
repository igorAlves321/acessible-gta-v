using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    public enum MudancaDaMira
    {
        Nenhuma,
        Prendeu,
        PerdeuDeVista,

        /// <summary>O alvo fugiu pra longe ou deixou de ser inimigo.</summary>
        NaoEhMaisInimigo,
    }

    /// <summary>
    /// Segura a mira num inimigo enquanto o jogador quiser. Só escolhe quem o
    /// jogador enxerga, mira na cabeça se só ela aparece atrás de um carro, e solta quando o alvo morre, some, fica atrás de algo ou
    /// deixa de ser inimigo.
    /// </summary>
    public sealed class MiraPresa
    {
        // Quem está atrás da câmera não é alvo: virar de costas sozinho desorienta.
        private const float AnguloMaximo = 90f; // graus
        private const int CandidatosPorBusca = 5;

        /// <summary>Onde mirar, na ordem de preferência: o peito é mais fácil de acertar.</summary>
        private static readonly Bone[] PartesDoCorpo = { Bone.SkelSpine3, Bone.SkelHead };

        private const int IntervaloDaVisaoMs = 100;
        private const int ToleranciaSemVisaoMs = 500;
        private const int PausaDepoisDaMorteMs = 400;

        private readonly Intervalo _checagemDaVisao = new Intervalo(IntervaloDaVisaoMs);
        private Bone _parte = Bone.SkelSpine3;
        private int _vistoEm;
        private int _podeProcurarEm;

        /// <summary>Em quem a mira está presa, ou null.</summary>
        public Ped Alvo { get; private set; }

        public void Soltar() => Alvo = null;

        /// <summary>Chame a cada frame enquanto o jogador mira: a câmera precisa do ajuste em todos.</summary>
        public MudancaDaMira Atualizar(Ped jogador, IEnumerable<Ped> inimigos, int agora)
        {
            if (Alvo != null && Alvo.IsDead)
            {
                Soltar();
                _podeProcurarEm = agora + PausaDepoisDaMorteMs;
            }

            MudancaDaMira mudanca = MudancaDaMira.Nenhuma;
            if (_checagemDaVisao.Passou(agora))
                mudanca = Alvo == null ? Procurar(jogador, inimigos, agora) : ConferirAlvo(jogador, inimigos, agora);

            if (Alvo != null)
                ApontarCamera(jogador, Alvo.Bones[_parte].Position);
            return mudanca;
        }

        private MudancaDaMira Procurar(Ped jogador, IEnumerable<Ped> inimigos, int agora)
        {
            if (agora < _podeProcurarEm)
                return MudancaDaMira.Nenhuma;

            // Linha de visão é cara: só os mais perto do centro passam por ela.
            Alvo = inimigos
                .Select(inimigo => new { Pessoa = inimigo, Angulo = AnguloDoCentro(inimigo) })
                .Where(candidato => candidato.Angulo <= AnguloMaximo)
                .OrderBy(candidato => candidato.Angulo)
                .Take(CandidatosPorBusca)
                .Select(candidato => candidato.Pessoa)
                .FirstOrDefault(pessoa => AcharParteVisivel(jogador, pessoa));

            if (Alvo == null)
                return MudancaDaMira.Nenhuma;

            _vistoEm = agora;
            return MudancaDaMira.Prendeu;
        }

        private MudancaDaMira ConferirAlvo(Ped jogador, IEnumerable<Ped> inimigos, int agora)
        {
            if (!inimigos.Contains(Alvo))
            {
                Soltar();
                return MudancaDaMira.NaoEhMaisInimigo;
            }

            if (AcharParteVisivel(jogador, Alvo))
                _vistoEm = agora;

            if (agora - _vistoEm <= ToleranciaSemVisaoMs)
                return MudancaDaMira.Nenhuma;

            Soltar();
            return MudancaDaMira.PerdeuDeVista;
        }

        /// <summary>Escolhe onde mirar: o peito ou, com um carro na frente dele, a cabeça. False se nada aparece.</summary>
        private bool AcharParteVisivel(Ped jogador, Ped pessoa)
        {
            if (!Pessoas.TemLinhaDeVisao(jogador, pessoa))
                return false;

            foreach (Bone parte in PartesDoCorpo)
            {
                if (Pessoas.TemVeiculoNoMeio(jogador, pessoa.Bones[parte].Position, pessoa))
                    continue;

                _parte = parte;
                return true;
            }

            return false;
        }

        private static Vector3 Peito(Ped pessoa) => pessoa.Bones[Bone.SkelSpine3].Position;

        private static float AnguloDoCentro(Ped pessoa)
        {
            return Vector3.Angle(GameplayCamera.Direction, Peito(pessoa) - GameplayCamera.Position);
        }

        /// <summary>
        /// A câmera do jogo é ajustada em relação ao corpo do jogador. Ela anda
        /// quando gira, então a conta se acerta em alguns frames.
        /// </summary>
        private static void ApontarCamera(Ped jogador, Vector3 ponto)
        {
            Vector3 rumo = ponto - GameplayCamera.Position;
            float noChao = Geometria.SemAltura(rumo).Length();

            // O heading do GTA começa no norte e cresce no sentido contrário ao do relógio.
            float heading = Graus(Math.Atan2(-rumo.X, rumo.Y));
            GameplayCamera.RelativeHeading = PeloLadoMaisCurto(heading - jogador.Heading);
            GameplayCamera.RelativePitch = Graus(Math.Atan2(rumo.Z, noChao));
        }

        private static float Graus(double radianos) => (float)(radianos * 180.0 / Math.PI);

        /// <summary>O mesmo giro, entre -180 e 180 graus.</summary>
        private static float PeloLadoMaisCurto(float graus)
        {
            float resto = graus % 360f;
            if (resto > 180f)
                return resto - 360f;
            return resto < -180f ? resto + 360f : resto;
        }
    }
}

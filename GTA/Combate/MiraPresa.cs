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
    /// jogador enxerga, mira na parte do corpo que ele escolheu (o peito, se
    /// não escolheu), vai pra outra enquanto um carro esconde essa, e solta
    /// quando o alvo morre, some, fica atrás de algo ou deixa de ser inimigo.
    /// </summary>
    public sealed class MiraPresa
    {
        // Quem está atrás da câmera não é alvo: virar de costas sozinho desorienta.
        private const float AnguloMaximo = 90f; // graus
        private const int CandidatosPorBusca = 5;

        // Vetor mais curto que isso não tem direção: a pessoa está dentro da câmera.
        private const float TamanhoMinimo = 0.0001f;

        /// <summary>Com a parte escolhida atrás de um carro, a primeira destas que aparecer: o peito é mais fácil de acertar.</summary>
        private static readonly int[] PartesDeReserva = { ParteDoCorpo.Peito, ParteDoCorpo.Cabeca };

        private const int IntervaloDaVisaoMs = 100;
        private const int ToleranciaSemVisaoMs = 500;
        private const int PausaDepoisDaMorteMs = 400;

        private readonly Intervalo _checagemDaVisao = new Intervalo(IntervaloDaVisaoMs);
        private Bone _osso = Bone.SkelSpine3;
        private int _escolhida = ParteDoCorpo.Peito;
        private int _mirada = ParteDoCorpo.Peito;
        private int _vistoEm;
        private int _podeProcurarEm;

        /// <summary>Em quem a mira está presa, ou null.</summary>
        public Ped Alvo { get; private set; }

        /// <summary>Onde o jogador quer mirar. Vale pros próximos alvos também.</summary>
        public ParteDoCorpo ParteEscolhida => ParteDoCorpo.Todas[_escolhida];

        /// <summary>A parte escolhida está atrás de um veículo, e a mira foi pra outra até ela aparecer.</summary>
        public bool EscolhidaEscondida { get; private set; }

        /// <summary>Onde a mira está agora: a escolhida ou, com ela escondida, a de reserva.</summary>
        public ParteDoCorpo ParteMirada => ParteDoCorpo.Todas[_mirada];

        public void Soltar() => Alvo = null;

        /// <summary>
        /// Sobe (-1) ou desce (1) pelo corpo, dando a volta, e a mira já vai pra parte nova.
        /// False se o alvo não aparece agora: aí nada muda, nem a escolha.
        /// </summary>
        public bool TrocarParte(int sentido, Ped jogador)
        {
            int antes = _escolhida;
            _escolhida = Numeros.AndarEmCirculo(_escolhida, sentido, ParteDoCorpo.Todas.Length);
            if (Alvo == null || AcharParteVisivel(jogador, Alvo))
                return true;

            _escolhida = antes;
            return false;
        }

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
                ApontarCamera(jogador, Alvo.Bones[_osso].Position);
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

        /// <summary>Escolhe onde mirar: a parte escolhida ou, com um carro na frente dela, uma de reserva. False se nada aparece.</summary>
        private bool AcharParteVisivel(Ped jogador, Ped pessoa)
        {
            if (!Pessoas.TemLinhaDeVisao(jogador, pessoa))
                return false;

            if (AcharOssoVisivel(jogador, pessoa, _escolhida))
            {
                EscolhidaEscondida = false;
                return true;
            }

            foreach (int reserva in PartesDeReserva)
            {
                if (reserva != _escolhida && AcharOssoVisivel(jogador, pessoa, reserva))
                {
                    EscolhidaEscondida = true;
                    return true;
                }
            }

            return false;
        }

        private bool AcharOssoVisivel(Ped jogador, Ped pessoa, int parte)
        {
            foreach (Bone osso in ParteDoCorpo.Todas[parte].Ossos)
            {
                if (Pessoas.TemVeiculoNoMeio(jogador, pessoa.Bones[osso].Position, pessoa))
                    continue;

                _osso = osso;
                _mirada = parte;
                return true;
            }

            return false;
        }

        private static Vector3 Peito(Ped pessoa) => pessoa.Bones[Bone.SkelSpine3].Position;

        /// <summary>
        /// Graus entre o centro da tela e o peito da pessoa. A conta é feita aqui, com o
        /// cosseno limitado a [-1, 1]: com a mira bem em cima, o arredondamento passa
        /// de 1, o arco-cosseno dá NaN, e quem está na mira sairia da lista.
        /// </summary>
        private static float AnguloDoCentro(Ped pessoa)
        {
            Vector3 centro = GameplayCamera.Direction;
            Vector3 ateOPeito = Peito(pessoa) - GameplayCamera.Position;
            float tamanhos = centro.Length() * ateOPeito.Length();
            if (tamanhos < TamanhoMinimo)
                return 0f;

            float cosseno = Numeros.Limitar(Vector3.Dot(centro, ateOPeito) / tamanhos, -1f, 1f);
            return Graus(Math.Acos(cosseno));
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

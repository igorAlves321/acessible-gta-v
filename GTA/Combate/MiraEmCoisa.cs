using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    public enum TrocaDaParte
    {
        Trocou,

        /// <summary>O alvo só tem uma parte agora: nada muda.</summary>
        SoUmaParte,

        /// <summary>A parte nova não aparece agora: a escolha não mudou.</summary>
        NaoAparece,
    }

    /// <summary>
    /// A mira presa num veículo, objeto ou ponto marcado: escolhe o que o jogador enxerga mais perto do
    /// centro da tela, mira na parte escolhida (o meio, se não escolheu), vai pra
    /// outra enquanto essa não aparece, e solta quando o alvo é destruído, some,
    /// fica atrás de algo ou deixa de ser alvo (o marcador sumiu).
    /// </summary>
    public sealed class MiraEmCoisa
    {
        // Atrás da câmera não é alvo: virar de costas sozinho desorienta.
        private const float AnguloMaximo = 90f; // graus
        private const int CandidatosPorBusca = 5;

        // Pra trocar de alvo, só os mais perto passam pela linha de visão, que é cara.
        private const int CandidatosPraTroca = 8;

        private const int IntervaloDaVisaoMs = 100;

        // Veículo andando some atrás de poste e árvore por um instante; não vale soltar por isso.
        private const int ToleranciaSemVisaoMs = 800;
        private const int PausaDepoisDeDestruirMs = 400;

        // O raio bate na lataria um pouco antes do ponto do osso; até aqui ainda é o alvo.
        private const float FolgaDoPonto = 0.6f; // metros

        private readonly Intervalo _checagemDaVisao = new Intervalo(IntervaloDaVisaoMs);
        private string _chaveEscolhida;
        private ParteDaCoisa _mirada;
        private int _indiceDoPonto;
        private int _vistoEm;
        private int _podeProcurarEm;

        /// <summary>No que a mira está presa, ou null.</summary>
        public CoisaNaMira Alvo { get; private set; }

        /// <summary>Onde a mira está agora: a parte escolhida ou, com ela escondida, outra.</summary>
        public ParteDaCoisa ParteMirada => _mirada;

        /// <summary>A parte que o jogador escolheu neste alvo. Vale pros próximos também.</summary>
        public ParteDaCoisa ParteEscolhida => Alvo == null ? null : Escolhida(Alvo);

        /// <summary>A parte escolhida existe nesta coisa, mas não aparece, e a mira foi pra outra.</summary>
        public bool EscolhidaEscondida { get; private set; }

        public void Soltar() => Alvo = null;

        /// <summary>Chame a cada frame enquanto o jogador mira: a câmera precisa do ajuste em todos.</summary>
        public MudancaDaMira Atualizar(Ped jogador, IReadOnlyList<CoisaNaMira> candidatos, int agora)
        {
            if (Alvo != null && Alvo.Destruida)
            {
                Soltar();
                _podeProcurarEm = agora + PausaDepoisDeDestruirMs;
                return MudancaDaMira.AlvoDestruido;
            }

            if (Alvo != null && !Alvo.Existe)
            {
                Soltar();
                return MudancaDaMira.NaoEhMaisInimigo;
            }

            MudancaDaMira mudanca = MudancaDaMira.Nenhuma;
            if (_checagemDaVisao.Passou(agora))
                mudanca = Alvo == null ? Procurar(jogador, candidatos, agora) : ConferirAlvo(jogador, candidatos, agora);

            if (Alvo != null && PontoMirado(jogador, out Vector3 ponto))
                CameraDaMira.Apontar(jogador, ponto);
            return mudanca;
        }

        /// <summary>Sobe (-1) ou desce (1) pelas partes que o alvo tem agora, dando a volta.</summary>
        public TrocaDaParte TrocarParte(int sentido, Ped jogador)
        {
            List<ParteDaCoisa> existentes = Alvo.Partes.Where(parte => parte.Pontos(Alvo, jogador).Any()).ToList();
            if (existentes.Count < 2)
                return TrocaDaParte.SoUmaParte;

            string antes = _chaveEscolhida;
            int atual = existentes.FindIndex(parte => parte.Chave == Escolhida(Alvo).Chave);
            if (atual < 0)
                atual = System.Math.Max(0, existentes.FindIndex(parte => parte.Chave == _mirada?.Chave));

            _chaveEscolhida = existentes[Numeros.AndarEmCirculo(atual, sentido, existentes.Count)].Chave;
            if (AcharParteVisivel(jogador, Alvo) && !EscolhidaEscondida)
                return TrocaDaParte.Trocou;

            _chaveEscolhida = antes;
            AcharParteVisivel(jogador, Alvo);
            return TrocaDaParte.NaoAparece;
        }

        /// <summary>
        /// Passa pro próximo (1) ou anterior (-1) alvo visível, pela distância. False se não
        /// há outro à vista: aí a mira fica onde está.
        /// </summary>
        public bool TrocarAlvo(int sentido, Ped jogador, IReadOnlyList<CoisaNaMira> candidatos, int agora)
        {
            List<CoisaNaMira> visiveis = candidatos
                .OrderBy(coisa => jogador.Position.DistanceToSquared(coisa.Centro))
                .Take(CandidatosPraTroca)
                .Where(coisa => coisa.MesmaQue(Alvo) || AlgumaParteVisivel(jogador, coisa))
                .ToList();

            int atual = visiveis.FindIndex(coisa => coisa.MesmaQue(Alvo));
            if (visiveis.Count == 0 || (visiveis.Count == 1 && atual == 0))
                return false;

            CoisaNaMira novo = visiveis[atual < 0 ? 0 : Numeros.AndarEmCirculo(atual, sentido, visiveis.Count)];
            if (!AcharParteVisivel(jogador, novo))
                return false;

            Alvo = novo;
            _vistoEm = agora;
            return true;
        }

        private MudancaDaMira Procurar(Ped jogador, IReadOnlyList<CoisaNaMira> candidatos, int agora)
        {
            if (agora < _podeProcurarEm)
                return MudancaDaMira.Nenhuma;

            CoisaNaMira achado = candidatos
                .Select(coisa => new { Coisa = coisa, Angulo = CameraDaMira.AnguloDoCentro(coisa.Centro) })
                .Where(candidato => candidato.Angulo <= AnguloMaximo)
                .OrderBy(candidato => candidato.Angulo)
                .Take(CandidatosPorBusca)
                .Select(candidato => candidato.Coisa)
                .FirstOrDefault(coisa => AcharParteVisivel(jogador, coisa));

            if (achado == null)
                return MudancaDaMira.Nenhuma;

            Alvo = achado;
            _vistoEm = agora;
            return MudancaDaMira.Prendeu;
        }

        private MudancaDaMira ConferirAlvo(Ped jogador, IReadOnlyList<CoisaNaMira> candidatos, int agora)
        {
            if (!candidatos.Any(coisa => coisa.MesmaQue(Alvo)))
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

        private ParteDaCoisa Escolhida(CoisaNaMira coisa)
        {
            return coisa.Partes.FirstOrDefault(parte => parte.Chave == _chaveEscolhida)
                ?? coisa.Partes.First(parte => parte.Chave == coisa.ChaveDaPartePadrao);
        }

        /// <summary>A parte escolhida, se aparece; senão a padrão, e depois qualquer outra. False se nada aparece.</summary>
        private bool AcharParteVisivel(Ped jogador, CoisaNaMira coisa)
        {
            ParteDaCoisa escolhida = Escolhida(coisa);
            if (AcharPontoVisivel(jogador, coisa, escolhida))
            {
                EscolhidaEscondida = false;
                return true;
            }

            // Escondida só quando a escolhida existe: pneu de helicóptero não "está escondido", não há.
            bool escolhidaExiste = escolhida.Pontos(coisa, jogador).Any();
            IEnumerable<ParteDaCoisa> reservas = coisa.Partes
                .Where(parte => parte != escolhida)
                .OrderBy(parte => parte.Chave == coisa.ChaveDaPartePadrao ? 0 : 1);

            foreach (ParteDaCoisa reserva in reservas)
            {
                if (AcharPontoVisivel(jogador, coisa, reserva))
                {
                    EscolhidaEscondida = escolhidaExiste;
                    return true;
                }
            }

            return false;
        }

        private bool AlgumaParteVisivel(Ped jogador, CoisaNaMira coisa) =>
            coisa.Partes.Any(parte => parte.Pontos(coisa, jogador).Any(ponto => PontoVisivel(jogador, ponto, coisa.Entidade)));

        private bool AcharPontoVisivel(Ped jogador, CoisaNaMira coisa, ParteDaCoisa parte)
        {
            int indice = 0;
            foreach (Vector3 ponto in parte.Pontos(coisa, jogador))
            {
                if (PontoVisivel(jogador, ponto, coisa.Entidade))
                {
                    _mirada = parte;
                    _indiceDoPonto = indice;
                    return true;
                }

                indice++;
            }

            return false;
        }

        /// <summary>O ponto de agora da parte mirada: o veículo anda, então o ponto é lido a cada frame.</summary>
        private bool PontoMirado(Ped jogador, out Vector3 ponto)
        {
            ponto = Vector3.Zero;
            if (_mirada == null)
                return false;

            List<Vector3> pontos = _mirada.Pontos(Alvo, jogador).ToList();
            if (pontos.Count == 0)
                return false;

            ponto = pontos[_indiceDoPonto < pontos.Count ? _indiceDoPonto : 0];
            return true;
        }

        /// <summary>Nada no meio entre a câmera e o ponto, ou o que está no meio é o próprio alvo (null num ponto marcado).</summary>
        private static bool PontoVisivel(Ped jogador, Vector3 ponto, Entity alvo)
        {
            const IntersectFlags oQueTapa = IntersectFlags.Map | IntersectFlags.Vehicles | IntersectFlags.Objects;
            RaycastResult raio = World.Raycast(GameplayCamera.Position, ponto, oQueTapa, Corpo.De(jogador));
            if (!raio.DidHit)
                return true;
            if (alvo != null && raio.HitEntity != null && raio.HitEntity.Handle == alvo.Handle)
                return true;
            return raio.HitPosition.DistanceTo(ponto) <= FolgaDoPonto;
        }
    }
}

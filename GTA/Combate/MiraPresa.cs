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

        /// <summary>O veículo mirado foi destruído.</summary>
        AlvoDestruido,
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
        private const float QualquerAngulo = 180f; // graus
        private const int CandidatosPorBusca = 5;

        /// <summary>Com a parte escolhida atrás de um carro, a primeira destas que aparecer: o peito é mais fácil de acertar.</summary>
        private static readonly int[] PartesDeReserva = { ParteDoCorpo.Peito, ParteDoCorpo.Cabeca };

        private const int IntervaloDaVisaoMs = 100;
        private const int ToleranciaSemVisaoMs = 500;
        private const int PausaDepoisDaMorteMs = 400;

        /// <summary>O alvo da missão conta como se estivesse na metade da distância.</summary>
        private const float VantagemDoAlvoDaMissao = 0.5f;

        // Trocar de alvo no meio só por um bem mais perto: senão a mira ficaria pulando.
        private const int IntervaloDaTrocaMs = 500;
        private const float BemMaisPerto = 0.6f;

        private readonly Intervalo _checagemDaVisao = new Intervalo(IntervaloDaVisaoMs);
        private readonly Intervalo _checagemDaTroca = new Intervalo(IntervaloDaTrocaMs);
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

        /// <summary>Tem um amigo do jogador colado no alvo: só a cabeça é segura.</summary>
        public bool SoACabeca { get; private set; }

        public Vector3 PontoMirado => Alvo.Bones[_osso].Position;

        public void Soltar()
        {
            Alvo = null;
            SoACabeca = false;
        }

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
        /// <param name="vemPrimeiro">Quem a missão quer: ganha de outro um pouco mais perto.</param>
        /// <param name="linhaLivre">Se o tiro chega nele sem pegar num amigo.</param>
        /// <param name="temAmigoColado">Se um amigo cobre o corpo do alvo.</param>
        /// <param name="tambemAtras">Vale quem está atrás da câmera: o piloto cuida da mira.</param>
        public MudancaDaMira Atualizar(Ped jogador, IEnumerable<Ped> inimigos, Func<Ped, bool> vemPrimeiro,
            Func<Ped, bool> linhaLivre, Func<Ped, bool> temAmigoColado, bool tambemAtras, int agora)
        {
            if (Alvo != null && Alvo.IsDead)
            {
                Soltar();
                _podeProcurarEm = agora + PausaDepoisDaMorteMs;
            }

            MudancaDaMira mudanca = MudancaDaMira.Nenhuma;
            if (_checagemDaVisao.Passou(agora))
            {
                // A cada checagem: o amigo pode se soltar.
                if (Alvo != null)
                    SoACabeca = temAmigoColado(Alvo);
                
                float angulo = tambemAtras ? QualquerAngulo : AnguloMaximo;
                Func<Ped> melhor = () => Melhor(jogador, inimigos, vemPrimeiro, linhaLivre, angulo);
                mudanca = Alvo == null ? Procurar(melhor, agora) : ConferirAlvo(jogador, inimigos, agora);
                if (Alvo != null && mudanca == MudancaDaMira.Nenhuma && _checagemDaTroca.Passou(agora)
                    && TrocarPorMelhor(jogador, melhor, linhaLivre, agora))
                    mudanca = MudancaDaMira.Prendeu;
                if (mudanca == MudancaDaMira.Prendeu && temAmigoColado(Alvo))
                {
                    SoACabeca = true;
                    AcharParteVisivel(jogador, Alvo);
                }
            }

            if (Alvo != null)
                ApontarCamera(jogador, PontoMirado);
            return mudanca;
        }

        private MudancaDaMira Procurar(Func<Ped> melhor, int agora)
        {
            if (agora < _podeProcurarEm)
                return MudancaDaMira.Nenhuma;

            Alvo = melhor();
            if (Alvo == null)
                return MudancaDaMira.Nenhuma;

            _vistoEm = agora;
            return MudancaDaMira.Prendeu;
        }

        /// <summary>O mais perto do jogador que ele enxerga e em quem dá pra atirar sem pegar num amigo, ou null.</summary>
        private Ped Melhor(Ped jogador, IEnumerable<Ped> inimigos, Func<Ped, bool> vemPrimeiro,
            Func<Ped, bool> linhaLivre, float anguloMaximo)
        {
            // Linha de visão é cara: só os mais perto passam por ela.
            return inimigos
                .Where(inimigo => AnguloDoCentro(inimigo) <= anguloMaximo)
                .OrderBy(inimigo => Distancia(jogador, inimigo) * (vemPrimeiro(inimigo) ? VantagemDoAlvoDaMissao : 1f))
                .Take(CandidatosPorBusca)
                .FirstOrDefault(pessoa => AcharParteVisivel(jogador, pessoa) && linhaLivre(pessoa));
        }

        /// <summary>Larga o alvo por outro bem mais perto, ou quando um amigo entrou na frente deste. True se trocou.</summary>
        private bool TrocarPorMelhor(Ped jogador, Func<Ped> melhor, Func<Ped, bool> linhaLivre, int agora)
        {
            bool soACabeca = SoACabeca;
            SoACabeca = false;
            Ped outro = melhor();
            bool troca = outro != null && outro != Alvo
                && (Distancia(jogador, outro) < Distancia(jogador, Alvo) * BemMaisPerto || !linhaLivre(Alvo));
            if (troca)
            {
                Alvo = outro;
                _vistoEm = agora;
                return true;
            }

            // A busca mexeu na parte mirada: volta pra deste alvo.
            SoACabeca = soACabeca;
            AcharParteVisivel(jogador, Alvo);
            return false;
        }

        private static float Distancia(Ped jogador, Ped pessoa) => jogador.Position.DistanceTo(pessoa.Position);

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

            if (SoACabeca)
                return AcharOssoVisivel(jogador, pessoa, ParteDoCorpo.Cabeca);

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

        private static float AnguloDoCentro(Ped pessoa) => CameraDaMira.AnguloDoCentro(Peito(pessoa));

        private static void ApontarCamera(Ped jogador, Vector3 ponto) => CameraDaMira.Apontar(jogador, ponto);
    }
}

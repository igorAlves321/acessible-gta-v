using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Leva o jogador, com o veículo se ele dirige, até um destino. Vai em etapas,
    /// um pouco a cada tick: segura no lugar enquanto o jogo carrega o chão, acha
    /// onde pousar, solta e confere se não caiu. Se algo falha, volta pra origem.
    /// </summary>
    public sealed class Teleporte
    {
        private enum Etapa { Parado, Saindo, Carregando, Pousando, Conferindo, Voltando }

        private const int IntervaloDaBuscaMs = 250;

        // Antes disso, a resposta do jogo ainda pode ser do lugar antigo.
        private const int EsperaMinimaMs = 700;

        // Depois disso, aceita o próprio ponto se não apareceu rua nem calçada.
        private const int EsperaPeloMelhorLugarMs = 5000;

        private const int LimiteDoCarregamentoMs = 15000;
        private const int LimiteDoPousoMs = 3000;
        private const int LimiteDaVoltaMs = 8000;
        private const int TempoDeConferenciaMs = 1200;

        // Caiu mais que isso depois de solto: atravessou o chão.
        private const float QuedaAceita = 4f;

        // Sem saber a altura do destino, espera um pouco em cada uma: o jogo carrega
        // o chão em volta do jogador, e ele pode ser praia ou topo de montanha.
        private static readonly float[] AlturasDeEspera = { 100f, 300f, 500f, 700f };
        private const int TempoEmCadaAlturaMs = 1200;

        private const float DesvioQueValeFalar = 10f;

        private readonly Intervalo _busca = new Intervalo(IntervaloDaBuscaMs);
        private Etapa _etapa = Etapa.Parado;
        private int _etapaDesde;
        private DestinoDeTeleporte _destino;
        private Entity _corpo;
        private Vector3 _origem;
        private Vector3 _rotacaoDeOrigem;
        private Pouso _pouso;

        /// <summary>O que falar ao voltar pra origem. Null é a volta por não achar lugar seguro.</summary>
        private string _avisoDaVolta;

        public bool EmAndamento => _etapa != Etapa.Parado;

        private int TempoNaEtapa => Game.GameTime - _etapaDesde;

        private Vehicle Veiculo => _corpo as Vehicle;

        /// <summary>Começa a viagem, ou fala por que não dá.</summary>
        public void Iniciar(DestinoDeTeleporte destino)
        {
            string motivo = EmAndamento ? Texto.De("Espere, o teleporte ainda não terminou.") : MotivoPraNaoIr();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _destino = destino;
            _avisoDaVolta = null;
            _corpo = Corpo.De(Game.Player.Character);
            _origem = _corpo.Position;
            _rotacaoDeOrigem = _corpo.Rotation;
            IrPara(Etapa.Saindo);
            Fala.Pedir(Texto.De("Indo: {0}.", destino.Nome));
        }

        private static string MotivoPraNaoIr()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
                return motivo;

            Ped eu = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            if (veiculo == null)
                return null;
            if (veiculo.IsTrain)
                return Texto.De("Não dá pra teleportar de dentro do trem.");

            return veiculo.Driver == eu ? null : Texto.De("Você está de passageiro. Saia do veículo ou dirija pra teleportar.");
        }

        public void Tick()
        {
            if (!EmAndamento || Game.IsPaused)
                return;

            if (!_corpo.Exists() || Game.Player.Character.IsDead)
            {
                Cancelar();
                Fala.Pedir(Texto.De("Teleporte cancelado."), PrioridadeDaFala.Critica);
                return;
            }

            if (MomentoDoJogo.JogoNoControle)
            {
                LargarPraCena();
                return;
            }

            // Sem isso dava pra sair do veículo enquanto ele espera no alto.
            Game.DisableAllControlsThisFrame();

            switch (_etapa)
            {
                case Etapa.Saindo: Sair(); break;
                case Etapa.Carregando: Carregar(); break;
                case Etapa.Pousando: Pousar(); break;
                case Etapa.Conferindo: Conferir(); break;
                case Etapa.Voltando: Voltar(); break;
            }
        }

        /// <summary>Fim do mod no meio da viagem: devolve pra origem na hora, porque não vai haver outro tick.</summary>
        public void Encerrar()
        {
            if (EmAndamento && _etapa != Etapa.Conferindo && _corpo.Exists())
                _corpo.PositionNoOffset = _origem;
            Cancelar();
        }

        /// <summary>
        /// O lugar começou uma missão ou uma cena, e agora quem põe o jogador no
        /// lugar é o jogo. Só volta pra origem se ele ainda espera no alto.
        /// </summary>
        /// <summary>Quem pediu o teleporte desistiu: volta pra origem e avisa ao chegar.</summary>
        public void DesistirAPedido()
        {
            if (!EmAndamento)
                return;

            _avisoDaVolta = Texto.De("Você voltou pra onde estava.");
            Desistir();
        }

        private void LargarPraCena()
        {
            if (_etapa == Etapa.Carregando && !_destino.AlturaConhecida)
                _corpo.PositionNoOffset = _origem;

            Cancelar();
            Fala.Pedir(Texto.De("Teleporte interrompido, o jogo assumiu o controle."), PrioridadeDaFala.Critica);
        }

        /// <summary>Para onde estiver e solta o jogador.</summary>
        private void Cancelar()
        {
            if (!EmAndamento)
                return;

            _etapa = Etapa.Parado;
            if (_corpo != null && _corpo.Exists())
                _corpo.IsPositionFrozen = false;
        }

        /// <summary>Algo deu errado no meio: volta pra origem em vez de soltar no alto.</summary>
        public void Desistir()
        {
            // Se o erro foi na própria volta, tentar voltar de novo não acabaria nunca.
            if (_etapa == Etapa.Voltando || _corpo == null || !_corpo.Exists())
                Cancelar();
            else if (EmAndamento)
                ComecarAVoltar();
        }

        private void Sair()
        {
            Vector3 espera = _destino.Posicao;
            espera.Z = _destino.AlturaConhecida ? espera.Z + 1f : AlturasDeEspera[0];
            Segurar(espera);
            IrPara(Etapa.Carregando);
        }

        private void Carregar()
        {
            PedirColisao(_corpo.Position);
            if (TempoNaEtapa > LimiteDoCarregamentoMs)
            {
                ComecarAVoltar();
                return;
            }

            if (TempoNaEtapa < EsperaMinimaMs || !_busca.Passou(Game.GameTime))
                return;

            bool aceitarSegundaOpcao = TempoNaEtapa > EsperaPeloMelhorLugarMs;
            if (!BuscaDePouso.Tentar(_destino, Veiculo, aceitarSegundaOpcao, out _pouso))
            {
                TrocarAlturaDeEspera();
                return;
            }

            Segurar(_pouso.Posicao);
            if (_pouso.Rumo.HasValue)
                _corpo.Rotation = new Vector3(0f, 0f, _pouso.Rumo.Value);
            IrPara(Etapa.Pousando);
        }

        private void TrocarAlturaDeEspera()
        {
            if (_destino.AlturaConhecida)
                return;

            Vector3 espera = _destino.Posicao;
            espera.Z = AlturasDeEspera[TempoNaEtapa / TempoEmCadaAlturaMs % AlturasDeEspera.Length];
            Segurar(espera);
        }

        private void Pousar()
        {
            PedirColisao(_pouso.Posicao);
            if (!ColisaoCarregada() && TempoNaEtapa < LimiteDoPousoMs)
                return;

            Soltar();
            if (!_pouso.NaAgua)
                Veiculo?.PlaceOnGround();
            IrPara(Etapa.Conferindo);
        }

        private void Conferir()
        {
            if (TempoNaEtapa < TempoDeConferenciaMs)
                return;

            bool caiu = !_pouso.NaAgua && _corpo.Position.Z < _pouso.Posicao.Z - QuedaAceita;
            if (caiu)
            {
                ComecarAVoltar();
                return;
            }

            _etapa = Etapa.Parado;
            Fala.Pedir(DescreverChegada(), PrioridadeDaFala.Critica);
        }

        private void ComecarAVoltar()
        {
            Segurar(_origem);
            _corpo.PositionNoOffset = _origem;
            _corpo.Rotation = _rotacaoDeOrigem;
            IrPara(Etapa.Voltando);
        }

        private void Voltar()
        {
            PedirColisao(_origem);
            bool carregou = TempoNaEtapa > EsperaMinimaMs && ColisaoCarregada();
            if (!carregou && TempoNaEtapa < LimiteDaVoltaMs)
                return;

            Soltar();
            _etapa = Etapa.Parado;
            Fala.Pedir(_avisoDaVolta ?? Texto.De("Não achei lugar seguro em {0}. Você voltou pra onde estava.", _destino.Nome),
                PrioridadeDaFala.Critica);
        }

        private string DescreverChegada()
        {
            Vector3 aqui = _corpo.Position;
            string texto = Texto.De("Chegou: {0}. {1}.", _destino.Nome, ModPrincipal.DescreverLugar(aqui));
            if (_pouso.NaAgua && Veiculo == null)
                texto += " " + Texto.De("Você está na água.");

            float desvio = Geometria.Distancia2D(aqui, _destino.Posicao);
            if (desvio > DesvioQueValeFalar)
                texto += " " + Texto.De("O ponto fica a {0}.", ModPrincipal.DescreverRumo(_destino.Posicao));
            return texto;
        }

        private void IrPara(Etapa etapa)
        {
            _etapa = etapa;
            _etapaDesde = Game.GameTime;
        }

        private void Segurar(Vector3 posicao)
        {
            _corpo.IsPositionFrozen = true;
            _corpo.Velocity = Vector3.Zero;
            _corpo.Position = posicao;
        }

        private void Soltar()
        {
            _corpo.IsPositionFrozen = false;
            _corpo.Velocity = Vector3.Zero;
        }

        private bool ColisaoCarregada() => Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, _corpo);

        private static void PedirColisao(Vector3 ponto)
        {
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, ponto.X, ponto.Y, ponto.Z);
        }
    }
}

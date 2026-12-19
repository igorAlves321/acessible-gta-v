using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Modo Completo: o jogador acelera, e o mod segura o carro na faixa, reduz
    /// antes da curva e mantém distância do carro da frente.
    ///
    /// Só mexe no volante sabendo em que faixa está. Sem isso, solta e avisa uma vez.
    /// </summary>
    public partial class ModPrincipal
    {
        private const float VelocidadeMinimaDaFaixa = 2f; // m/s

        /// <summary>Torto mais que isso em relação à rua, o jogador está fazendo outra coisa.</summary>
        private const float DesvioMaximoDoRumo = 40f; // graus

        // Perder a faixa precisa ser dito logo. Achar de novo só depois de firme,
        // pra não ficar alternando as duas falas onde os dados da rua falham.
        private const int EsperaPraAvisarSemFaixaMs = 1000;
        private const int EsperaPraAvisarComFaixaMs = 5000;
        private const float SegundosPraAvisarFimDoCaminho = 4f;
        private const float DistanciaMinimaDoFimDoCaminho = 30f;

        // Limite de velocidade. Freada em m/s², velocidades em m/s, força do freio de 0 a 1.
        private const float FreadaConfortavel = 2.5f;
        private const float SobraPraFrear = 1f;
        private const float FolgaDoAcelerador = 0.3f;
        private const float ForcaDoFreioPorSobra = 0.15f;
        private const float ForcaMinimaDoFreio = 0.1f;
        private const float ForcaMaximaDoFreio = 0.7f;

        // Carro da frente.
        private const float EspacoParado = 5f; // metros; mais que DistanciaParaSegurar, pra parar antes
        private const float GanhoDaDistancia = 0.35f;
        private const float VelocidadeDeQuemVemContra = -1f;
        private const int IntervaloEntreFalasDoCarroMs = 20000;

        // Vigia do volante: pediu isso tudo e a roda não virou.
        private const float CorrecaoQueTemQueVirar = 0.35f;
        private const float AnguloDeRodaParada = 1f; // graus
        private const int TempoSemResponderMs = 1500;

        private const int IntervaloDoLogDaFaixaMs = 5000;

        private readonly Persistencia _semFaixa = new Persistencia();
        private readonly Persistencia _comFaixa = new Persistencia();
        private readonly Persistencia _rodaSemResposta = new Persistencia();
        private readonly Intervalo _logDaFaixa = new Intervalo(IntervaloDoLogDaFaixaMs);
        private bool _segurandoFaixa;
        private bool _avisouSemFaixa;
        private bool _volantePerdido;
        private bool _rodaJaVirou;
        private int _proximaFalaDoCarro;
        private readonly CurvasAnunciadas _curvasReduzidas = new CurvasAnunciadas();
        private Vector3 _ultimoFimAvisado;

        private void DirigirNoModoCompleto(Vehicle veiculo, float velocidade)
        {
            if (_config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Completo)
                return;

            // O menu de pausa do mod não para o jogo: com ele aberto o carro continua
            // andando, e é quando o jogador menos pode dirigir. O mod segue guiando.
            LimitarPelaCurva(velocidade);
            LimitarPeloCarroDaFrente(velocidade);
            ManterNaFaixa(veiculo, velocidade);
            AvisarFimDoCaminho(veiculo, velocidade);
        }

        private void ManterNaFaixa(Vehicle veiculo, float velocidade)
        {
            string impedimento = PorQueNaoGuiar(veiculo);
            if (impedimento == null && !_volante.JogadorComAMao)
                impedimento = Seguir(veiculo, velocidade, pista => pista.CentroDaFaixaMaisPerto(pista.Lateral(veiculo.Position)));

            if (impedimento != null)
                SoltarFaixa(impedimento);
            else if (_volante.JogadorComAMao)
                SoltarFaixa("O jogador pegou o volante.");
            else
                AnotarFaixa(veiculo, velocidade);

            AvisarMudancaDeFaixa(impedimento != null, velocidade);
        }

        /// <summary>Null se os dados da pista são confiáveis pra mexer no volante; senão, o motivo.</summary>
        private string PorQueNaoGuiar(Vehicle veiculo)
        {
            if (_volantePerdido)
                return "O volante não responde.";
            if (!_caminho.Confiavel)
                return _temDadosDeRua ? "Nenhum trecho debaixo do carro." : "O jogo não carregou os nós de rua.";
            if (_caminho.Atual.Sentido != SentidoDaVia.AFavor)
                return "Sentido da via: " + _caminho.Atual.Sentido + ".";

            Vector3 frente = Geometria.DirecaoNoChao(veiculo.ForwardVector);
            if (Math.Abs(Geometria.GrausPraDireita(frente, _caminho.Atual.Rumo)) > DesvioMaximoDoRumo)
                return "O carro está torto na pista.";
            return veiculo.IsInAir ? "O carro está no ar." : null;
        }

        /// <summary>
        /// Vira o volante pra um ponto da rua à frente, no lado pedido. Serve à faixa
        /// e ao encostar. Devolve o motivo se a rua conhecida não chega até lá.
        /// </summary>
        private string Seguir(Vehicle veiculo, float velocidade, Func<TrechoDePista, float> lateral)
        {
            float distancia = CorrecaoDeFaixa.DistanciaDaMira(velocidade);
            if (!_caminho.TentarPontoAFrente(veiculo.Position, distancia, lateral, out Vector3 mira))
                return "O caminho conhecido acaba antes da mira.";

            bool freioDeMaoPuxado = Game.IsControlPressed(Control.VehicleHandbrake);
            if (velocidade < VelocidadeMinimaDaFaixa || freioDeMaoPuxado)
            {
                _rodaSemResposta.Zerar();
                return null;
            }

            float correcao = CorrecaoDeFaixa.Calcular(veiculo, mira, velocidade, _config.Direcao.ForcaDoVolante);
            _volante.Corrigir(correcao, Numeros.Limitar(Game.LastFrameTime, 0.005f, 0.1f));
            VigiarVolante(veiculo, velocidade);
            return null;
        }

        /// <summary>Uma linha no log ao pegar a faixa, e outra a cada 5 segundos, pra ajustar depois do teste.</summary>
        private void AnotarFaixa(Vehicle veiculo, float velocidade)
        {
            bool comecou = !_segurandoFaixa;
            _segurandoFaixa = true;
            if (comecou)
                _logDaFaixa.Reiniciar(Game.GameTime);
            else if (!_logDaFaixa.Passou(Game.GameTime))
                return;

            TrechoDePista pista = _caminho.Atual;
            float lateral = pista.Lateral(veiculo.Position);
            Log.Info((comecou ? "Peguei a faixa: lateral " : "Faixa: lateral ") + lateral.ToString("F1")
                + " m, centro " + pista.CentroDaFaixaMaisPerto(lateral).ToString("F1")
                + " m, correção " + _volante.Correcao.ToString("F2")
                + ", roda " + veiculo.SteeringAngle.ToString("F1") + " graus, " + velocidade.ToString("F1")
                + " m/s, trecho de " + pista);
        }

        private void SoltarFaixa(string motivo)
        {
            _rodaSemResposta.Zerar();
            if (!_segurandoFaixa)
                return;

            _segurandoFaixa = false;
            Log.Info("Soltei a faixa. " + motivo);
        }

        /// <summary>
        /// Avisa uma vez que perdeu a faixa, e uma vez que achou de novo. Com a mão
        /// no volante ou parado, o jogador não depende disso e o mod fica quieto.
        /// </summary>
        private void AvisarMudancaDeFaixa(bool semFaixa, float velocidade)
        {
            bool dependeDoMod = !_volante.JogadorComAMao && velocidade >= VelocidadeMinimaDaFaixa;
            int agora = Game.GameTime;
            if (_semFaixa.Durou(semFaixa && dependeDoMod, agora, EsperaPraAvisarSemFaixaMs)
                && !_avisouSemFaixa && !_volantePerdido)
            {
                _avisouSemFaixa = true;
                Fala.Pedir(Texto.De("Não sei onde está a faixa. O volante é seu."), PrioridadeDaFala.Critica);
            }

            if (_comFaixa.Durou(!semFaixa && dependeDoMod, agora, EsperaPraAvisarComFaixaMs) && _avisouSemFaixa)
            {
                _avisouSemFaixa = false;
                Fala.Pedir(Texto.De("Segurando a faixa de novo."));
            }
        }

        /// <summary>
        /// Se o jogo parar de obedecer, o jogador precisa saber na hora. Só vale
        /// depois de ter visto a roda virar uma vez: assim, uma leitura de ângulo
        /// que não funciona não vira alarme falso. Moto inclina em vez de virar.
        /// </summary>
        private void VigiarVolante(Vehicle veiculo, float velocidade)
        {
            float angulo = Math.Abs(veiculo.SteeringAngle);
            _rodaJaVirou |= angulo > 2f * AnguloDeRodaParada;

            bool semResposta = _rodaJaVirou && !veiculo.Model.IsBike && velocidade > VelocidadeMinimaDosAvisos
                && Math.Abs(_volante.Correcao) > CorrecaoQueTemQueVirar && angulo < AnguloDeRodaParada;
            if (!_rodaSemResposta.Durou(semResposta, Game.GameTime, TempoSemResponderMs))
                return;

            _volantePerdido = true;
            Log.Info("O volante não responde: correção " + _volante.Correcao.ToString("F2") + ", roda "
                + angulo.ToString("F1") + " graus.");
            Fala.Pedir(Texto.De("O assistente perdeu o volante. Dirija você."), PrioridadeDaFala.Critica);
        }

        private void LimitarPelaCurva(float velocidade)
        {
            CurvaAFrente curva = _curvas.MaisUrgente(velocidade);
            if (curva == null || !LimitarVelocidade(velocidade, curva.VelocidadePermitida(FreadaConfortavel))
                || !_curvasReduzidas.EhNova(curva))
                return;

            LogarCurva("Reduzindo pra curva", curva, velocidade);
            Fala.Pedir(curva.PraDireita
                ? Texto.De("Reduzindo. Curva à direita.")
                : Texto.De("Reduzindo. Curva à esquerda."));
        }

        private void LimitarPeloCarroDaFrente(float velocidade)
        {
            // Com a mão no volante o jogador está desviando: aí só vale o freio automático.
            bool temCarro = Game.GameTime <= _resultadoValidoAte
                && _entidadeDaFrente is Vehicle && _velocidadeDaFrente > VelocidadeDeQuemVemContra;
            if (!temCarro || _volante.JogadorComAMao)
                return;

            float espaco = EspacoParado + velocidade * _config.Direcao.SegundosAteOCarroDaFrente;
            float limite = _velocidadeDaFrente + (_distanciaAoObstaculo - espaco) * GanhoDaDistancia;
            if (!LimitarVelocidade(velocidade, Math.Max(0f, limite)) || !JogadorAcelerando()
                || Game.GameTime < _proximaFalaDoCarro)
                return;

            _proximaFalaDoCarro = Game.GameTime + IntervaloEntreFalasDoCarroMs;
            Fala.Pedir(Texto.De("Carro à frente, a {0}. Mantendo distância.", TextoDeDistancia.Metros(_distanciaAoObstaculo)));
        }

        /// <summary>
        /// Acima do limite, tira o acelerador e, se sobrar velocidade, freia. Devolve
        /// true se precisou agir. Nunca freia quase parado: ali o freio vira ré.
        /// </summary>
        private bool LimitarVelocidade(float velocidade, float limite)
        {
            if (velocidade < limite - FolgaDoAcelerador)
                return false;

            _modLimitou = true;
            Game.DisableControlThisFrame(Control.VehicleAccelerate);

            // Com o freio automático agindo, escrever uma força menor soltaria o freio dele.
            float sobra = velocidade - limite;
            if (sobra > SobraPraFrear && velocidade > 1f && !_freioArmado)
                _freio.Frear(Numeros.Limitar(sobra * ForcaDoFreioPorSobra, ForcaMinimaDoFreio, ForcaMaximaDoFreio));
            return true;
        }

        /// <summary>No fim de uma rua em T, o mod não escolhe o lado: pede pro jogador escolher.</summary>
        private void AvisarFimDoCaminho(Vehicle veiculo, float velocidade)
        {
            bool acabaNumCruzamento = _caminho.Confiavel && _caminho.Acaba
                && _caminho.Ultimo.NoFim.HasFlag(PropriedadesDoNo.Cruzamento);
            if (!acabaNumCruzamento || velocidade < VelocidadeMinimaDosAvisos)
                return;

            Vector3 fim = _caminho.Ultimo.Fim;
            float distancia = _caminho.DistanciaAteOFim(veiculo.Position);
            float antecedencia = Math.Max(DistanciaMinimaDoFimDoCaminho, velocidade * SegundosPraAvisarFimDoCaminho);
            if (distancia > antecedencia || Geometria.Distancia2D(fim, _ultimoFimAvisado) < TamanhoDoCruzamento)
                return;

            _ultimoFimAvisado = fim;
            if (NavegacaoJaDisseOndeVirar)
                return;

            Fala.Pedir(Texto.De("Não achei caminho reto. Escolha o lado em {0}.", TextoDeDistancia.MetrosRedondos(distancia)),
                PrioridadeDaFala.Critica);
        }

        private void ZerarContagensDaFaixa()
        {
            _semFaixa.Zerar();
            _comFaixa.Zerar();
            _rodaSemResposta.Zerar();
        }

        private void ZerarModoCompleto()
        {
            _avisouSemFaixa = false;
            _curvasReduzidas.Limpar();
            _ultimoFimAvisado = Vector3.Zero;
        }
    }
}

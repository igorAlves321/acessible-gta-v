using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Encostar, pelo menu: leva o carro pra beira direita da pista e para lá, sem
    /// passar pela contramão. Funciona com o assistente em qualquer modo, até
    /// desligado. Freio ou volante do jogador cancela.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int TempoMaximoPraEncostarMs = 30000;
        private const int TempoParadoPraTerminarMs = 1500;
        private const int TempoSemPistaPraDesistirMs = 1000;

        // Distâncias em metros, velocidades em m/s, freada em m/s².
        private const float FreadaAoEncostar = 2f;
        private const float DistanciaMinimaPraEncostar = 25f;
        private const float FolgaPraFrear = 10f;
        private const float VelocidadeMaximaEncostando = 10f;
        private const float EspacoAteABeira = 0.5f;
        private const float EncostadoDeVerdade = 1f;

        /// <summary>Chegando na vaga ainda longe da beira, anda mais um pouco pra terminar de entrar.</summary>
        private const float PassoExtra = 8f;
        private const float MaximoDePassosExtras = 40f;

        /// <summary>Não para em cima do cruzamento: passa dele e anda mais isso.</summary>
        private const float DepoisDoCruzamento = 25f;
        private const float AntesDoFimDaRua = 10f;

        // O acelerador leve que o mod usa pra chegar na beira quando o carro já está devagar.
        private const float AceleradorLeve = 0.35f;
        private const float VelocidadeDoAceleradorLeve = 4f;

        /// <summary>Abaixo disso o freio viraria ré: quem segura é o freio de mão.</summary>
        private const float VelocidadeDoFreioDeMao = 1.5f;

        private readonly Persistencia _paradoEncostando = new Persistencia();
        private readonly Persistencia _semPistaEncostando = new Persistencia();
        private bool _encostando;
        private int _encostarAte;
        private float _faltaPraParar;
        private float _metrosExtras;

        /// <summary>Item do menu: começa a encostar ou, se já está encostando, cancela.</summary>
        private void AlternarEncostar()
        {
            if (_encostando)
            {
                CancelarEncostar("");
                return;
            }

            Vehicle veiculo = CarroQueOJogadorDirige();
            if (veiculo != null && !_pilotoLigado && !_viaFalhou)
                AtualizarCaminho(veiculo, veiculo.Speed);

            string impedimento = PorQueNaoEncostar(veiculo);
            if (impedimento != null)
            {
                Fala.Pedir(impedimento);
                return;
            }

            float velocidade = veiculo.Speed;
            _encostando = true;
            _encostarAte = Game.GameTime + TempoMaximoPraEncostarMs;
            _faltaPraParar = Math.Max(DistanciaMinimaPraEncostar,
                velocidade * velocidade / (2f * FreadaAoEncostar) + FolgaPraFrear);
            _metrosExtras = 0f;
            _paradoEncostando.Zerar();
            _semPistaEncostando.Zerar();
            _volante.EsquecerJogador();
            _freio.EsquecerJogador();

            Log.Info("Encostando: faltam " + FaltaDeLado(veiculo).ToString("F1") + " m de lado e "
                + _faltaPraParar.ToString("F0") + " m de rua, trecho de " + _caminho.Atual);
            Fala.Pedir("Encostando à direita. Freio ou volante cancela.");
        }

        /// <summary>Null se dá pra encostar; senão, a frase que explica por que não.</summary>
        private string PorQueNaoEncostar(Vehicle veiculo)
        {
            if (_pilotoLigado)
                return "Desligue o piloto automático antes de encostar.";
            if (veiculo == null)
                return "Sente no banco do motorista de um carro pra encostar.";
            if (_viaFalhou || _volantePerdido)
                return "O assistente de direção teve um erro. Troque o modo dele pra tentar de novo.";
            if (!_caminho.Confiavel)
                return "Não sei onde está a pista aqui. Não dá pra encostar.";
            if (_caminho.Atual.Sentido == SentidoDaVia.Desconhecido)
                return "Não sei pra que lado esta rua anda. Não dá pra encostar.";
            if (_caminho.Atual.Sentido == SentidoDaVia.Contra || EstaNaContramao(_caminho.Atual, veiculo.Position))
                return "Você está na contramão. Volte pra sua faixa antes de encostar.";

            bool jaEncostado = veiculo.Speed < VelocidadeParadoAssistente
                && Math.Abs(FaltaDeLado(veiculo)) <= EncostadoDeVerdade;
            return jaEncostado ? "Você já está encostado." : null;
        }

        private void Encostar(Vehicle veiculo, float velocidade)
        {
            string cancelamento = PorQueCancelarEncostar();
            if (cancelamento != null)
            {
                CancelarEncostar(cancelamento);
                return;
            }

            string semPista = PorQueNaoGuiar(veiculo)
                ?? Seguir(veiculo, velocidade, pista => LateralDaBeira(veiculo, pista));
            if (_semPistaEncostando.Durou(semPista != null, Game.GameTime, TempoSemPistaPraDesistirMs))
            {
                Log.Info("Sem pista pra encostar. " + semPista);
                CancelarEncostar("Perdi a pista.");
                return;
            }

            if (_paradoEncostando.Durou(velocidade < VelocidadeParadoAssistente, Game.GameTime, TempoParadoPraTerminarMs))
            {
                TerminarDeEncostar(veiculo);
                return;
            }

            if (_caminho.Confiavel)
                AtualizarQuantoFalta(veiculo, velocidade);
            LevarAteAParada(velocidade);
            LimitarPeloCarroDaFrente(velocidade);
        }

        private string PorQueCancelarEncostar()
        {
            if (_volante.JogadorComAMao)
                return "Você pegou o volante.";
            if (_freio.JogadorFreando)
                return "Você freou.";
            return Game.GameTime > _encostarAte ? "Demorou demais." : null;
        }

        private static float LateralDaBeira(Vehicle veiculo, TrechoDePista pista)
        {
            var (tras, frente) = veiculo.Model.Dimensions;
            float meiaLargura = (frente.X - tras.X) / 2f;
            return pista.AteABeiraDireita - meiaLargura - EspacoAteABeira;
        }

        /// <summary>Metros de lado até a beira. Positivo = ainda tem que ir pra direita.</summary>
        private float FaltaDeLado(Vehicle veiculo)
        {
            return LateralDaBeira(veiculo, _caminho.Atual) - _caminho.Atual.Lateral(veiculo.Position);
        }

        private void AtualizarQuantoFalta(Vehicle veiculo, float velocidade)
        {
            float andou = velocidade * Game.LastFrameTime;
            _faltaPraParar = Math.Max(0f, _faltaPraParar - andou);

            bool longeDaBeira = FaltaDeLado(veiculo) > EncostadoDeVerdade;
            if (_faltaPraParar < PassoExtra && longeDaBeira && _metrosExtras < MaximoDePassosExtras)
            {
                _faltaPraParar = PassoExtra;
                _metrosExtras += andou;
            }

            int cruzamento = ProximoCruzamento();
            if (cruzamento >= 0)
            {
                float ateOCruzamento = _caminho.DistanciaAteOFimDo(cruzamento, veiculo.Position);
                if (ateOCruzamento < _faltaPraParar + PassoExtra)
                    _faltaPraParar = Math.Max(_faltaPraParar, ateOCruzamento + DepoisDoCruzamento);
            }

            // A rua acaba antes: melhor parar cedo do que sair dela.
            if (_caminho.Acaba)
                _faltaPraParar = Math.Min(_faltaPraParar,
                    Math.Max(0f, _caminho.DistanciaAteOFim(veiculo.Position) - AntesDoFimDaRua));
        }

        private void LevarAteAParada(float velocidade)
        {
            float alvo = Math.Min(VelocidadeMaximaEncostando, (float)Math.Sqrt(2f * FreadaAoEncostar * _faltaPraParar));
            if (LimitarVelocidade(velocidade, alvo))
            {
                if (alvo < VelocidadeDoFreioDeMao && velocidade < VelocidadeDoFreioDeMao)
                    Game.SetControlValueNormalized(Control.VehicleHandbrake, 1f);
                return;
            }

            // Se o freio automático tirou o acelerador neste frame, o jogo ignora este valor.
            if (velocidade < Math.Min(alvo - 1f, VelocidadeDoAceleradorLeve))
                Game.SetControlValueNormalized(Control.VehicleAccelerate, AceleradorLeve);
        }

        private void TerminarDeEncostar(Vehicle veiculo)
        {
            _encostando = false;
            float falta = _caminho.Confiavel ? FaltaDeLado(veiculo) : float.NaN;
            Log.Info("Terminei de encostar. Falta de lado: " + falta.ToString("F1") + " m.");

            string texto = "Carro parado.";
            if (Math.Abs(falta) <= EncostadoDeVerdade)
                texto = "Carro encostado.";
            else if (falta > 0f)
                texto = "Carro parado, mas a " + TextoDeDistancia.Metros(falta) + " da beira da pista.";
            Fala.Pedir(texto + " O volante é seu.", PrioridadeDaFala.Critica);
        }

        private void CancelarEncostar(string motivo)
        {
            if (!_encostando)
                return;

            _encostando = false;
            string explicacao = motivo.Length > 0 ? motivo + " " : "";
            Fala.Pedir("Encostar cancelado. " + explicacao + "O volante é seu.", PrioridadeDaFala.Critica);
        }
    }
}

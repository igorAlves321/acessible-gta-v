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
        private const int TempoParadoPraTerminarMs = 1500;

        /// <summary>Parado com o mod acelerando: pode ser só um carro pesado saindo do lugar.</summary>
        private const int TempoSemSairDoLugarMs = 4000;

        private const int TempoSemPistaPraDesistirMs = 1000;
        private const float EspacoAteABeira = 0.5f; // metros

        /// <summary>O quanto do acelerador o mod usa pra chegar na beira, de 0 a 1.</summary>
        private const float AceleradorLeve = 0.35f;

        /// <summary>Abaixo disso o freio viraria ré: quem segura é o freio de mão.</summary>
        private const float VelocidadeDoFreioDeMao = 1.5f;

        private readonly Persistencia _paradoEncostando = new Persistencia();
        private readonly Persistencia _semPistaEncostando = new Persistencia();
        private readonly ParadaNaBeira _parada = new ParadaNaBeira();
        private bool _encostando;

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

            _encostando = true;
            _parada.Comecar(veiculo.Speed);
            _paradoEncostando.Zerar();
            _semPistaEncostando.Zerar();
            ZerarContagensDaFaixa();
            _volante.EsquecerJogador();
            _freio.EsquecerJogador();

            Log.Info("Encostando a " + veiculo.Speed.ToString("F1") + " m/s: faltam "
                + FaltaDeLado(veiculo).ToString("F1") + " m de lado, trecho de " + _caminho.Atual);
            Fala.Pedir(Texto.De("Encostando à direita. Freio ou volante cancela."));
        }

        /// <summary>Null se dá pra encostar; senão, a frase que explica por que não.</summary>
        private string PorQueNaoEncostar(Vehicle veiculo)
        {
            if (_pilotoLigado)
                return Texto.De("Desligue o piloto automático antes de encostar.");
            if (veiculo == null)
                return Texto.De("Sente no banco do motorista de um carro pra encostar.");
            if (_viaFalhou || _volantePerdido)
                return Texto.De("O assistente de direção teve um erro. Troque o modo dele pra tentar de novo.");
            if (!_caminho.Confiavel)
                return Texto.De("Não sei onde está a pista aqui. Não dá pra encostar.");
            if (_caminho.Atual.Sentido == SentidoDaVia.Desconhecido)
                return Texto.De("Não sei pra que lado esta rua anda. Não dá pra encostar.");
            if (_caminho.Atual.Sentido == SentidoDaVia.Contra || EstaNaContramao(_caminho.Atual, veiculo.Position))
                return Texto.De("Você está na contramão. Volte pra sua faixa antes de encostar.");

            bool jaEncostado = veiculo.Speed < VelocidadeParadoAssistente
                && Math.Abs(FaltaDeLado(veiculo)) <= ParadaNaBeira.Encostado;
            return jaEncostado ? Texto.De("Você já está encostado.") : null;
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
                ?? Seguir(veiculo, velocidade, pista => LateralPraEncostar(veiculo, pista));
            if (_semPistaEncostando.Durou(semPista != null, Game.GameTime, TempoSemPistaPraDesistirMs))
            {
                Log.Info("Sem pista pra encostar. " + semPista);
                CancelarEncostar(Texto.De("Perdi a pista."));
                return;
            }

            int espera = _parada.PrecisaAcelerar(velocidade) ? TempoSemSairDoLugarMs : TempoParadoPraTerminarMs;
            if (_paradoEncostando.Durou(velocidade < VelocidadeParadoAssistente, Game.GameTime, espera))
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
                return Texto.De("Você pegou o volante.");
            if (_freio.JogadorFreando)
                return Texto.De("Você freou.");
            return _parada.Demorou ? Texto.De("Demorou demais.") : null;
        }

        /// <summary>Rápido, continua na faixa; só vai pro lado depois de reduzir.</summary>
        private float LateralPraEncostar(Vehicle veiculo, TrechoDePista pista)
        {
            return _parada.Reduzindo
                ? pista.CentroDaFaixaMaisPerto(pista.Lateral(veiculo.Position))
                : LateralDaBeira(veiculo, pista);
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
            _parada.Andar(velocidade, Game.LastFrameTime, FaltaDeLado(veiculo));

            int cruzamento = ProximoCruzamento();
            if (cruzamento >= 0)
                _parada.PassarDoCruzamento(_caminho.DistanciaAteOFimDo(cruzamento, veiculo.Position));
            if (_caminho.Acaba)
                _parada.PararAntesDoFim(_caminho.DistanciaAteOFim(veiculo.Position));
        }

        private void LevarAteAParada(float velocidade)
        {
            float alvo = _parada.VelocidadeAlvo;
            if (LimitarVelocidade(velocidade, alvo))
            {
                if (alvo < VelocidadeDoFreioDeMao && velocidade < VelocidadeDoFreioDeMao)
                    Game.SetControlValueNormalized(Control.VehicleHandbrake, 1f);
                return;
            }

            // Se o freio automático tirou o acelerador neste frame, o jogo ignora este valor.
            if (_parada.PrecisaAcelerar(velocidade))
                Game.SetControlValueNormalized(Control.VehicleAccelerate, AceleradorLeve);
        }

        private void TerminarDeEncostar(Vehicle veiculo)
        {
            _encostando = false;
            float falta = _caminho.Confiavel ? FaltaDeLado(veiculo) : float.NaN;
            Log.Info("Terminei de encostar. Falta de lado: " + falta.ToString("F1") + " m.");

            string texto = Texto.De("Carro parado.");
            if (Math.Abs(falta) <= ParadaNaBeira.Encostado)
                texto = Texto.De("Carro encostado.");
            else if (falta > 0f)
                texto = Texto.De("Carro parado, mas a {0} da beira da pista.", TextoDeDistancia.Metros(falta));
            Fala.Pedir(texto + " " + Texto.De("O volante é seu."), PrioridadeDaFala.Critica);
        }

        /// <summary>Para de encostar com o jogador dirigindo: o volante volta pra ele.</summary>
        private void CancelarEncostar(string motivo)
        {
            if (!_encostando)
                return;

            _encostando = false;
            string explicacao = motivo.Length > 0 ? motivo + " " : "";
            Fala.Pedir(Texto.De("Encostar cancelado.") + " " + explicacao + Texto.De("O volante é seu."), PrioridadeDaFala.Critica);
        }

        /// <summary>
        /// O jogador não está mais dirigindo: saiu, morreu, o carro quebrou ou o
        /// piloto assumiu. Não há volante pra devolver, e o piloto já fala por
        /// si. Nos outros casos, só diz que desistiu.
        /// </summary>
        private void EsquecerEncostar()
        {
            if (!_encostando)
                return;

            _encostando = false;
            Log.Info("Encostar cancelado: o jogador não está mais dirigindo.");
            if (!_pilotoLigado)
                Fala.Pedir(Texto.De("Encostar cancelado."));
        }
    }
}

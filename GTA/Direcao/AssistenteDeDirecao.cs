using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    public enum ModoDoAssistente
    {
        /// <summary>O jogador dirige sozinho.</summary>
        Desligado,

        /// <summary>O jogador dirige, e o mod avisa e freia antes de bater.</summary>
        Assistivo,

        /// <summary>O jogador acelera, e o mod também segura a faixa, a velocidade e a distância.</summary>
        Completo,

        /// <summary>O jogador só acelera e freia; o piloto do jogo vira o volante e faz as curvas até o waypoint.</summary>
        Guiado,
    }

    /// <summary>
    /// Assistente de direção. Nos modos Assistivo e Completo, olha à frente do
    /// carro, calcula em quanto tempo ele bate no que está lá e, conforme esse
    /// tempo, avisa com tons e freia sozinho. Parado colado num obstáculo, segura
    /// o acelerador.
    ///
    /// Este arquivo tem o modo e o ciclo. O resto está separado por assunto:
    /// - DirecaoFrente.cs: o que tem à frente do carro.
    /// - DirecaoFreio.cs: freio automático, acelerador preso e os tons.
    /// - DirecaoVibracao.cs: o controle vibra junto com os tons.
    /// - DirecaoVia.cs: o ciclo do que depende dos dados de rua do jogo.
    /// - DirecaoAvisos.cs: fora da pista, contramão, cruzamento e curva forte.
    /// - DirecaoCompleta.cs: modo Completo (faixa, velocidade e distância).
    /// - DirecaoGuiada.cs: modo Guiado (o piloto do jogo no volante, o jogador nos pedais).
    /// - DirecaoEncostar.cs: para o carro no acostamento.
    /// - DirecaoPreso.cs: acelerando sem sair do lugar.
    /// - DirecaoChao.cs e ChaoNoCaminho.cs: água e queda no caminho do carro, em qualquer modo.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>
        /// O assistente está mesmo olhando à frente agora. Ligado na configuração
        /// não basta: ele não age de passageiro, em barco, de ré ou sem leitura.
        /// </summary>
        private bool _assistenteAgindo;

        /// <summary>Ctrl+NumPad asterisco: passa pro próximo modo do assistente e salva.</summary>
        private void AlternarAssistenteDeDirecao()
        {
            _config.ModoDoAssistenteDeDirecao = ModoSeguinte(_config.ModoDoAssistenteDeDirecao);
            _config.Salvar();
            CancelarEncostar("");
            ZerarAssistente();
            DarOutraChanceAVia();

            Fala.Pedir(ExplicarModo(_config.ModoDoAssistenteDeDirecao));
        }

        private static ModoDoAssistente ModoSeguinte(ModoDoAssistente modo)
        {
            switch (modo)
            {
                case ModoDoAssistente.Desligado: return ModoDoAssistente.Assistivo;
                case ModoDoAssistente.Assistivo: return ModoDoAssistente.Completo;
                case ModoDoAssistente.Completo: return ModoDoAssistente.Guiado;
                default: return ModoDoAssistente.Desligado;
            }
        }

        private static string ExplicarModo(ModoDoAssistente modo)
        {
            switch (modo)
            {
                case ModoDoAssistente.Assistivo:
                    return Texto.De("Assistente de direção assistivo. Ele avisa e freia antes de bater.");
                case ModoDoAssistente.Completo:
                    return Texto.De("Assistente de direção completo. Você acelera, e ele segura o carro na faixa, "
                        + "reduz antes das curvas e mantém distância do carro da frente. "
                        + "Mexeu no volante, o controle é seu.");
                case ModoDoAssistente.Guiado:
                    return Texto.De("Assistente de direção guiado. Você só acelera e freia, e o piloto vira o volante "
                        + "e faz as curvas até o waypoint. Mexeu no volante, o controle é seu.");
                default:
                    return Texto.De("Assistente de direção desligado.");
            }
        }

        /// <summary>Roda todo frame: o teste de colisão precisa ser lido a cada frame.</summary>
        private void TickAssistenteDeDirecao()
        {
            if (TickDirecaoGuiada())
                return;

            bool ligado = _config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Desligado || _encostando;
            Vehicle veiculo = ligado && !_pilotoLigado ? CarroQueOJogadorDirige() : null;
            if (veiculo == null)
            {
                EsquecerEncostar();
                ZerarAssistente();
                return;
            }

            Vector3 frente = veiculo.ForwardVector;
            float velocidadeFrente = Vector3.Dot(veiculo.Velocity, frente);

            LerTesteDaFrente(velocidadeFrente);
            if (!_testePendente && Game.GameTime >= _proximoTeste)
                IniciarTesteDaFrente(veiculo, frente, velocidadeFrente);

            bool resultadoValido = Game.GameTime <= _resultadoValidoAte;
            float tempo = resultadoValido ? _tempoAteBater : float.PositiveInfinity;
            float distancia = resultadoValido ? _distanciaAoObstaculo : float.PositiveInfinity;

            // Dando ré: o assistente não olha pra trás ainda.
            if (velocidadeFrente < -VelocidadeParadoAssistente)
            {
                _assistenteAgindo = false;
                _freioArmado = false;
                _segurando = false;
                PararVibracaoDaDirecao();
                LargarDirecaoDeRe();
                return;
            }

            _assistenteAgindo = resultadoValido;
            DecidirFreio(tempo, velocidadeFrente);
            DecidirSegurar(distancia, velocidadeFrente);
            AplicarFreioOuSegurar(velocidadeFrente);
            AvisarPerigoAFrente(tempo, velocidadeFrente);

            TickVia(veiculo, velocidadeFrente);
        }

        /// <summary>O veículo de rua com o jogador no volante, ou null.</summary>
        private static Vehicle CarroQueOJogadorDirige()
        {
            Ped jogador = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(jogador);
            bool dirigindo = veiculo != null && !veiculo.IsDead
                && veiculo.Driver == jogador && Veiculos.EhDeRua(veiculo);
            return dirigindo ? veiculo : null;
        }

        private void ZerarAssistente()
        {
            _assistenteAgindo = false;
            _freioArmado = false;
            _segurando = false;
            _avisouBloqueio = false;
            _testePendente = false;
            PararVibracaoDaDirecao();
            EsquecerObstaculo();
            ZerarVia();
        }
    }
}

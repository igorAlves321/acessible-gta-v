using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    public enum ModoDoAssistente
    {
        /// <summary>O jogador dirige sozinho.</summary>
        Desligado,

        /// <summary>O jogador dirige, e o mod avisa e freia antes de bater.</summary>
        Assistivo,
    }

    /// <summary>
    /// Assistente de direção, modo Assistivo: olha à frente do carro, calcula em
    /// quanto tempo ele bate no que está lá e, conforme esse tempo, avisa com tons
    /// e freia sozinho. Parado colado num obstáculo, segura o acelerador.
    ///
    /// Os três tons:
    /// - tom limpo que sobe: tem algo à frente; quanto mais agudo e rápido, mais perto da batida.
    /// - zumbido fixo: freia agora; mais rápido e mais alto quanto mais perto.
    /// - ronco grave: o caminho está bloqueado e o mod está segurando o carro.
    /// </summary>
    public partial class ModPrincipal
    {
        // Tempos até a batida, em segundos.
        private const float TempoParaAvisar = 3.5f;
        private const float TempoParaZumbir = 1.8f;
        private const float TempoParaFrear = 0.9f;
        private const float TempoDeEmergencia = 0.4f;
        private const float TempoParaSoltarOFreio = 1.6f;

        // Velocidades, em m/s, na direção da frente do carro.
        private const float VelocidadeMinimaParaFrear = 2.2f;
        private const float VelocidadeParadoAssistente = 0.5f;

        /// <summary>Parado e com algo a menos disso do para-choque, o acelerador fica preso.</summary>
        private const float DistanciaParaSegurar = 3.5f;

        private const int IntervaloEntreTestesMs = 50;
        private const int ValidadeDoTesteMs = 300;
        private const int IntervaloEntreFalasDoFreioMs = 4000;

        private ShapeTestHandle _testeFrente;
        private bool _testePendente;
        private Vector3 _testeInicio;
        private Vector3 _testeDirecao;
        private int _proximoTeste;

        private float _tempoAteBater = float.PositiveInfinity;
        private float _distanciaAoObstaculo = float.PositiveInfinity;
        private int _resultadoValidoAte;

        /// <summary>
        /// O assistente está mesmo olhando à frente agora. Ligado na configuração
        /// não basta: ele não age de passageiro, em barco, de ré ou sem leitura.
        /// </summary>
        private bool _assistenteAgindo;

        private bool _freioArmado;
        private bool _segurando;
        private int _proximoTomDeAviso;
        private int _proximoTomDeFreio;
        private int _proximoRonco;
        private int _ultimaFalaDoFreio = -IntervaloEntreFalasDoFreioMs;
        private bool _avisouBloqueio;

        /// <summary>Ctrl+NumPad asterisco: troca o modo do assistente e salva.</summary>
        private void AlternarAssistenteDeDirecao()
        {
            _config.ModoDoAssistenteDeDirecao = _config.ModoDoAssistenteDeDirecao == ModoDoAssistente.Desligado
                ? ModoDoAssistente.Assistivo
                : ModoDoAssistente.Desligado;
            _config.Salvar();
            ZerarAssistente();

            Fala.Pedir(_config.ModoDoAssistenteDeDirecao == ModoDoAssistente.Assistivo
                ? "Assistente de direção assistivo. Ele avisa e freia antes de bater."
                : "Assistente de direção desligado.");
        }

        /// <summary>Roda todo frame: o teste de colisão precisa ser lido a cada frame.</summary>
        private void TickAssistenteDeDirecao()
        {
            if (_config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Assistivo || _pilotoLigado)
            {
                ZerarAssistente();
                return;
            }

            Ped jogador = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(jogador);
            if (veiculo == null || veiculo.IsDead
                || veiculo.Driver != jogador || !Veiculos.EhDeRua(veiculo))
            {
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
                return;
            }

            _assistenteAgindo = resultadoValido;
            DecidirFreio(tempo, velocidadeFrente);
            DecidirSegurar(distancia, velocidadeFrente);

            if (_freioArmado && velocidadeFrente > 1f)
            {
                // Não desabilita o freio: o jogo jogaria fora o valor escrito nele.
                Game.DisableControlThisFrame(Control.VehicleAccelerate);
                Game.SetControlValueNormalized(Control.VehicleBrake, 1f);
            }
            else if (_segurando)
            {
                // Parado, freio vira ré. Aqui só tira o acelerador.
                Game.DisableControlThisFrame(Control.VehicleAccelerate);
            }

            // Falado uma vez por bloqueio, só quando o jogador tenta acelerar.
            if (_segurando && !_avisouBloqueio && JogadorAcelerando())
            {
                _avisouBloqueio = true;
                Fala.Pedir("Caminho bloqueado à frente. Dê ré ou espere.");
            }

            TocarTonsDoAssistente(tempo, velocidadeFrente);
        }

        /// <summary>O acelerador está desabilitado enquanto o mod segura, então lê o valor bruto.</summary>
        private static bool JogadorAcelerando()
        {
            return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)Control.VehicleAccelerate);
        }

        private void DecidirFreio(float tempo, float velocidadeFrente)
        {
            if (!_freioArmado)
            {
                bool perigo = tempo <= TempoParaFrear && velocidadeFrente > VelocidadeMinimaParaFrear;
                bool emergencia = tempo <= TempoDeEmergencia && velocidadeFrente > VelocidadeParadoAssistente;
                if (!perigo && !emergencia)
                    return;

                _freioArmado = true;
                Log.Info("Freio automático: " + tempo.ToString("F2") + " s até bater, "
                    + velocidadeFrente.ToString("F1") + " m/s.");
                if (Game.GameTime - _ultimaFalaDoFreio > IntervaloEntreFalasDoFreioMs)
                {
                    _ultimaFalaDoFreio = Game.GameTime;
                    Fala.Pedir("Freio automático.");
                }
            }
            else if (tempo >= TempoParaSoltarOFreio || velocidadeFrente < VelocidadeParadoAssistente)
            {
                _freioArmado = false;
            }
        }

        private void DecidirSegurar(float distancia, float velocidadeFrente)
        {
            bool deveSegurar = _config.SegurarAceleradorColadoEmObstaculo
                && velocidadeFrente < 1f
                && distancia <= DistanciaParaSegurar;

            if (!deveSegurar)
                _avisouBloqueio = false;

            _segurando = deveSegurar;
        }

        private void TocarTonsDoAssistente(float tempo, float velocidadeFrente)
        {
            if (!_config.TonsDoAssistenteDeDirecao)
                return;

            float volume = _config.VolumeDosTonsDoAssistente;
            int agora = Game.GameTime;

            if (_segurando)
            {
                if (JogadorAcelerando() && agora >= _proximoRonco)
                {
                    _proximoRonco = agora + 700;
                    Tons.Tocar(70f, 250, FormaDeOnda.DenteDeSerra, volume);
                }
                return;
            }

            if (velocidadeFrente < 1f)
                return;

            if (tempo <= TempoParaZumbir)
            {
                float urgencia = Numeros.Limitar01((TempoParaZumbir - tempo) / (TempoParaZumbir - 0.2f));
                if (agora >= _proximoTomDeFreio)
                {
                    _proximoTomDeFreio = agora + (int)(300 - 220 * urgencia);
                    Tons.Tocar(280f, 60, FormaDeOnda.DenteDeSerra, volume * (0.5f + 0.5f * urgencia));
                }
            }
            else if (tempo <= TempoParaAvisar)
            {
                float urgencia = Numeros.Limitar01((TempoParaAvisar - tempo) / (TempoParaAvisar - TempoParaZumbir));
                if (agora >= _proximoTomDeAviso)
                {
                    _proximoTomDeAviso = agora + (int)(450 - 250 * urgencia);
                    Tons.Tocar(600f + 900f * urgencia, 70, FormaDeOnda.Seno, volume * 0.7f);
                }
            }
        }

        private void IniciarTesteDaFrente(Vehicle veiculo, Vector3 frente, float velocidadeFrente)
        {
            var (traseiraBaixa, frenteAlta) = veiculo.Model.Dimensions;
            float meiaLargura = (frenteAlta.X - traseiraBaixa.X) / 2f;
            float raio = Numeros.Limitar(meiaLargura, 0.4f, 1.2f);

            // Começa logo à frente do para-choque, perto da altura do capô.
            float altura = traseiraBaixa.Z + raio + 0.3f;
            _testeInicio = veiculo.GetOffsetPosition(new Vector3(0f, frenteAlta.Y + 0.2f, altura));
            _testeDirecao = frente;

            float alcance = Numeros.Limitar(Math.Max(0f, velocidadeFrente) * (TempoParaAvisar + 0.5f) + 4f, 8f, 80f);
            Vector3 fim = _testeInicio + frente * alcance;

            _testeFrente = ShapeTest.StartTestSweptSphere(_testeInicio, fim, raio,
                IntersectFlags.Map | IntersectFlags.Vehicles | IntersectFlags.Peds | IntersectFlags.Objects,
                veiculo);
            _testePendente = true;
            _proximoTeste = Game.GameTime + IntervaloEntreTestesMs;
        }

        private void LerTesteDaFrente(float velocidadeFrente)
        {
            if (!_testePendente)
                return;

            ShapeTestStatus status = _testeFrente.GetResult(out ShapeTestResult resultado);
            if (status == ShapeTestStatus.NotReady)
                return;

            _testePendente = false;
            if (status != ShapeTestStatus.Ready)
                return;

            _resultadoValidoAte = Game.GameTime + ValidadeDoTesteMs;

            // Chão e rampa (normal apontando pra cima) não contam como obstáculo.
            if (!resultado.DidHit || resultado.SurfaceNormal.Z > 0.7f)
            {
                EsquecerObstaculo();
                return;
            }

            float distancia = Math.Max(0f, Vector3.Dot(resultado.HitPosition - _testeInicio, _testeDirecao));
            float aproximacao = velocidadeFrente;
            if (resultado.TryGetHitEntity(out Entity atingido) && atingido != null && atingido.Exists())
                aproximacao -= Vector3.Dot(atingido.Velocity, _testeDirecao);

            _distanciaAoObstaculo = distancia;
            _tempoAteBater = aproximacao > 0.3f ? distancia / aproximacao : float.PositiveInfinity;
        }

        private void ZerarAssistente()
        {
            _assistenteAgindo = false;
            _freioArmado = false;
            _segurando = false;
            _avisouBloqueio = false;
            _testePendente = false;
            EsquecerObstaculo();
        }

        private void EsquecerObstaculo()
        {
            _tempoAteBater = float.PositiveInfinity;
            _distanciaAoObstaculo = float.PositiveInfinity;
        }
    }
}

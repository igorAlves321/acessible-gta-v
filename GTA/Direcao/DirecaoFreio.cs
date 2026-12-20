using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Freio automático, acelerador preso com o caminho bloqueado, e os tons que
    /// contam as duas coisas:
    /// - tom limpo que sobe: tem algo à frente; quanto mais agudo e rápido, mais perto da batida.
    /// - zumbido fixo: freia agora; mais rápido e mais alto quanto mais perto.
    /// - ronco grave: o caminho está bloqueado e o mod está segurando o carro.
    /// Com a opção ligada, o controle vibra junto (DirecaoVibracao.cs).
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

        private const int IntervaloEntreFalasDoFreioMs = 4000;

        private bool _freioArmado;
        private bool _segurando;
        private int _proximoTomDeAviso;
        private int _proximoTomDeFreio;
        private int _proximoRonco;
        private int _ultimaFalaDoFreio = -IntervaloEntreFalasDoFreioMs;
        private bool _avisouBloqueio;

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
                    Fala.Pedir(Texto.De("Freio automático."));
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

        private void AplicarFreioOuSegurar(float velocidadeFrente)
        {
            if (_freioArmado && velocidadeFrente > 1f)
            {
                // Não desabilita o freio: o jogo jogaria fora o valor escrito nele.
                Game.DisableControlThisFrame(Control.VehicleAccelerate);
                Game.SetControlValueNormalized(Control.VehicleBrake, 1f);
                _freio.AvisarEscritaDeFora();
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
                Fala.Pedir(Texto.De("Caminho bloqueado à frente. Dê ré ou espere."));
            }
        }

        /// <summary>
        /// Os tons e a vibração saem no mesmo momento. Cada um tem a sua opção, e
        /// o ritmo é o mesmo com qualquer um dos dois desligado.
        /// </summary>
        private void AvisarPerigoAFrente(float tempo, float velocidadeFrente)
        {
            bool tons = _config.TonsDoAssistenteDeDirecao;
            bool vibrar = PodeVibrarNaDirecao();
            bool avisando = (tons || vibrar) && AvisarNoRitmo(tempo, velocidadeFrente, tons, vibrar);

            // O pulso de agora já é curto, mas o aviso acabou: a mão não pode continuar tremendo.
            if (!avisando || !vibrar)
                PararVibracaoDaDirecao();
        }

        /// <summary>Toca o pulso da vez, se chegou a hora dele. False se não há aviso nenhum agora.</summary>
        private bool AvisarNoRitmo(float tempo, float velocidadeFrente, bool tons, bool vibrar)
        {
            float volume = _config.VolumeDosTonsDoAssistente;
            int agora = Game.GameTime;

            if (_segurando)
            {
                if (!JogadorAcelerando())
                    return false;

                if (agora >= _proximoRonco)
                {
                    _proximoRonco = agora + 700;
                    if (tons)
                        Tons.Tocar(70f, 250, FormaDeOnda.DenteDeSerra, volume);
                    if (vibrar)
                        VibrarBloqueio();
                }
                return true;
            }

            if (velocidadeFrente < 1f)
                return false;

            if (tempo <= TempoParaZumbir)
            {
                float urgencia = Numeros.Limitar01((TempoParaZumbir - tempo) / (TempoParaZumbir - 0.2f));
                if (agora >= _proximoTomDeFreio)
                {
                    _proximoTomDeFreio = agora + (int)(300 - 220 * urgencia);
                    if (tons)
                        Tons.Tocar(280f, 60, FormaDeOnda.DenteDeSerra, volume * (0.5f + 0.5f * urgencia));
                    if (vibrar)
                        VibrarFreio(urgencia);
                }
                return true;
            }

            if (tempo <= TempoParaAvisar)
            {
                float urgencia = Numeros.Limitar01((TempoParaAvisar - tempo) / (TempoParaAvisar - TempoParaZumbir));
                if (agora >= _proximoTomDeAviso)
                {
                    _proximoTomDeAviso = agora + (int)(450 - 250 * urgencia);
                    if (tons)
                        Tons.Tocar(600f + 900f * urgencia, 70, FormaDeOnda.Seno, volume * 0.7f);
                    if (vibrar)
                        VibrarPerigo(urgencia);
                }
                return true;
            }

            return false;
        }
    }
}

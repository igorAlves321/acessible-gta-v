using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Vibração do controle nos avisos de batida do assistente. Vibra no mesmo
    /// momento do tom, mesmo com os tons desligados:
    /// - perigo à frente: toque curto e leve, mais forte quanto mais perto.
    /// - freia agora: toque firme, mais forte e mais rápido quanto mais perto.
    /// - acelerador segurado: tremor longo e fraco.
    /// </summary>
    public partial class ModPrincipal
    {
        // Forças de 0 a 1. O perigo não pode chegar perto do freio, senão os dois se confundem na mão.
        private const float ForcaDoPerigoMinima = 0.2f;
        private const float ForcaDoPerigoMaxima = 0.5f;
        private const float ForcaDoFreioMinima = 0.65f;
        private const float ForcaDoFreioMaxima = 1f;
        private const float ForcaDoBloqueio = 0.35f;

        // Duração de cada pulso. Menor que o menor intervalo entre pulsos, pra o ritmo ser sentido:
        // o perigo repete a cada 200 ms no mínimo, o freio a cada 80 ms, e o bloqueio a cada 700 ms.
        private const int PulsoDoPerigoMs = 60;
        private const int PulsoDoFreioMs = 60;
        private const int PulsoDoBloqueioMs = 250;

        private readonly Interrupcao _interrupcaoDaVibracao = new Interrupcao();
        private bool _vibrouNaDirecao;

        /// <summary>Opção ligada, controle em uso, menu de pausa fechado, e nada tirou o jogador do jogo (missão não conta).</summary>
        private bool PodeVibrarNaDirecao()
        {
            // Com o menu de pausa aberto, o controle está navegando no menu, não dirigindo.
            if (!_config.Direcao.VibracaoDoControle || MenuDePausaAberto || ControlesDoJogador.NoTecladoEMouse())
                return false;
            if (_interrupcaoDaVibracao.MotivoForaDeMissao() == null)
                return true;

            // O personagem de agora vira a base, senão uma troca calaria a vibração pra sempre.
            _interrupcaoDaVibracao.Comecar();
            return false;
        }

        private void VibrarPerigo(float urgencia) =>
            VibrarNaDirecao(PulsoDoPerigoMs, ForcaDoPerigoMinima + (ForcaDoPerigoMaxima - ForcaDoPerigoMinima) * urgencia);

        private void VibrarFreio(float urgencia) =>
            VibrarNaDirecao(PulsoDoFreioMs, ForcaDoFreioMinima + (ForcaDoFreioMaxima - ForcaDoFreioMinima) * urgencia);

        private void VibrarBloqueio() => VibrarNaDirecao(PulsoDoBloqueioMs, ForcaDoBloqueio);

        private void VibrarNaDirecao(int duracaoMs, float forca)
        {
            VibracaoDoControle.Pulsar(duracaoMs, forca);
            _vibrouNaDirecao = true;
        }

        /// <summary>Corta o pulso que ainda pode estar tocando. Se nada vibrou, não chama o jogo.</summary>
        private void PararVibracaoDaDirecao()
        {
            if (!_vibrouNaDirecao)
                return;

            _vibrouNaDirecao = false;
            VibracaoDoControle.Parar();
        }
    }
}

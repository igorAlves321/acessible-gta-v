using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>Os avisos de coisas que o piloto já resolve sozinho.</summary>
    internal enum AvisoCalavel
    {
        Radar,
        Transito,
        Queda,
        Agua,
        Ladeira,
        Cobertura,
        BipeDoItem,
    }

    /// <summary>
    /// Decide se um aviso toca agora. Com o piloto ligado, ele cala, a não ser que o jogador
    /// tenha ligado o aviso na mão depois disso: aí vale a escolha dele até o piloto desligar.
    /// Não mexe na configuração, então nada precisa ser desfeito.
    /// </summary>
    internal sealed class SilencioDoPiloto
    {
        private readonly Dictionary<AvisoCalavel, bool> _ligadoAntes = new Dictionary<AvisoCalavel, bool>();
        private readonly HashSet<AvisoCalavel> _ligadosNaMao = new HashSet<AvisoCalavel>();

        /// <summary>Chame em todo tick, até com o aviso desligado: é assim que ele vê o jogador ligar.</summary>
        /// <param name="ligado">O que a opção do aviso diz agora.</param>
        /// <param name="calar">O piloto está ligado e a opção de calar também.</param>
        public bool Toca(AvisoCalavel aviso, bool ligado, bool calar)
        {
            bool acabouDeLigar = ligado && _ligadoAntes.TryGetValue(aviso, out bool antes) && !antes;
            _ligadoAntes[aviso] = ligado;

            if (!calar || !ligado)
                _ligadosNaMao.Remove(aviso);
            else if (acabouDeLigar)
                _ligadosNaMao.Add(aviso);

            return ligado && (!calar || _ligadosNaMao.Contains(aviso));
        }
    }

    public partial class ModPrincipal
    {
        private readonly SilencioDoPiloto _silencio = new SilencioDoPiloto();

        /// <summary>Conta também a parada na proteção e a de segurar a posição: o piloto continua sozinho depois.</summary>
        private bool PilotoCuidando => _pilotoLigado || _seguirDepoisDaProtecao || _seguraPosicao;

        /// <summary>Se um aviso que o piloto torna desnecessário toca agora.</summary>
        private bool AvisoToca(AvisoCalavel aviso, bool ligado) =>
            _silencio.Toca(aviso, ligado, PilotoCuidando && _config.Direcao.CalarAvisosComPiloto);
    }
}

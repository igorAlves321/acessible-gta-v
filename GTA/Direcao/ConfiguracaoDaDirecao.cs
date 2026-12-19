using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace GtaAcessivel
{
    /// <summary>Como um aviso do assistente chega ao jogador.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum FormaDeAviso
    {
        Desligado,
        Fala,
        Tom,
    }

    /// <summary>
    /// Ajustes do assistente de direção que usam os dados de rua do jogo, dentro
    /// do gtaAcessivel.json. Os avisos valem nos modos Assistivo e Completo.
    /// </summary>
    public class ConfiguracaoDaDirecao
    {
        public FormaDeAviso AvisoDeSaidaDaPista { get; set; } = FormaDeAviso.Fala;

        public FormaDeAviso AvisoDeContramao { get; set; } = FormaDeAviso.Fala;

        public FormaDeAviso AvisoDeCruzamento { get; set; } = FormaDeAviso.Fala;

        public FormaDeAviso AvisoDeCurvaForte { get; set; } = FormaDeAviso.Fala;

        /// <summary>Acelerando sem sair do lugar, diz o que está na frente.</summary>
        public bool AvisarCarroPreso { get; set; } = true;

        /// <summary>Modo Completo: multiplica a correção do volante. 1 = normal, 0,5 = metade.</summary>
        public float ForcaDoVolante { get; set; } = 1f;

        /// <summary>Modo Completo: distância até o carro da frente, em segundos de viagem.</summary>
        public float SegundosAteOCarroDaFrente { get; set; } = 1.6f;
    }
}

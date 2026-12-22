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

    /// <summary>Como o piloto automático dirige carro.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum EstiloDoPiloto
    {
        /// <summary>Respeita sinal. Seguindo alguém, fica atrás.</summary>
        Calmo,

        /// <summary>Passa sinal fechado. Seguindo alguém, tenta passar na frente.</summary>
        Corrida,

        /// <summary>Desvia do trânsito em vez de esperar, mas respeita sinal. Seguindo alguém, fica atrás.</summary>
        Agil,

        /// <summary>
        /// Como quem está jogando: rápido, ultrapassa pela contramão, não espera
        /// sinal e freia pouco nas curvas. Seguindo alguém, fica atrás.
        /// </summary>
        Jogador,
    }

    /// <summary>
    /// Ajustes do assistente de direção que usam os dados de rua do jogo, dentro
    /// do gtaAcessivel.json. Os avisos valem nos modos Assistivo e Completo.
    /// </summary>
    public class ConfiguracaoDaDirecao
    {
        /// <summary>Em missão, depois de chegar, o piloto vai sozinho pro objetivo seguinte.</summary>
        public bool PilotoSegueObjetivos { get; set; } = true;

        /// <summary>A pé, o piloto entra no veículo do destino, e pega o seu carro perto quando o destino é longe.</summary>
        public bool PilotoEntraNoVeiculo { get; set; } = true;

        /// <summary>Quando o carro não chega no ponto exato, o piloto desce e termina a pé.</summary>
        public bool PilotoTerminaAPe { get; set; } = true;

        /// <summary>Procurado, o piloto de carro foge da polícia antes de seguir viagem.</summary>
        public bool FugirDaPolicia { get; set; } = true;

        /// <summary>Com o piloto ligado, calam os avisos do que ele já resolve: radar, trânsito, chão, cobertura e bipe do item.</summary>
        public bool CalarAvisosComPiloto { get; set; } = true;

        /// <summary>O piloto a pé pega de passagem arma, vida, colete, munição e dinheiro.</summary>
        public bool PilotoPegaItens { get; set; } = true;

        // Fora desses limites o assistente viraria pro lado errado ou bateria no carro da frente.
        private const float ForcaMaxima = 2f;
        private const float MenorDistancia = 0.5f; // segundos
        private const float MaiorDistancia = 5f;

        private float _forcaDoVolante = 1f;
        private float _segundosAteOCarroDaFrente = 1.6f;

        /// <summary>Piloto automático de carro: "Calmo", "Agil", "Jogador" ou "Corrida".</summary>
        public EstiloDoPiloto EstiloDoPiloto { get; set; } = EstiloDoPiloto.Calmo;

        /// <summary>Piloto de carro: foge das rodovias quando dá pra chegar sem elas.</summary>
        public bool EvitarRodovias { get; set; }

        /// <summary>Piloto de carro: pode passar por estrada de terra e estacionamento.</summary>
        public bool UsarEstradasDeTerra { get; set; }

        public FormaDeAviso AvisoDeSaidaDaPista { get; set; } = FormaDeAviso.Fala;

        public FormaDeAviso AvisoDeContramao { get; set; } = FormaDeAviso.Fala;

        public FormaDeAviso AvisoDeCruzamento { get; set; } = FormaDeAviso.Fala;

        public FormaDeAviso AvisoDeCurvaForte { get; set; } = FormaDeAviso.Fala;

        /// <summary>Acelerando sem sair do lugar, diz o que está na frente.</summary>
        public bool AvisarCarroPreso { get; set; } = true;

        /// <summary>Dirigindo, avisa água no caminho do carro. Nos modos Assistivo e Completo, também freia.</summary>
        public bool AvisarAguaAFrente { get; set; } = true;

        /// <summary>Dirigindo, avisa queda ou barranco no caminho do carro. Nos modos Assistivo e Completo, também freia.</summary>
        public bool AvisarQuedaAFrente { get; set; } = true;

        /// <summary>
        /// Grava como você dirige em gtaAcessivel-direcao.csv, quatro vezes por
        /// segundo, pra ajustar o piloto automático. Desligado de fábrica.
        /// </summary>
        public bool GravarDirecao { get; set; }

        /// <summary>Os avisos de batida também vibram o controle, se ele estiver em uso. No teclado, não faz nada.</summary>
        public bool VibracaoDoControle { get; set; } = true;

        /// <summary>Modo Completo: multiplica a correção do volante. 1 = normal, 0,5 = metade. De 0 a 2.</summary>
        public float ForcaDoVolante
        {
            get => _forcaDoVolante;
            set => _forcaDoVolante = Numeros.Limitar(value, 0f, ForcaMaxima);
        }

        /// <summary>Modo Completo: distância até o carro da frente, em segundos de viagem. De 0,5 a 5.</summary>
        public float SegundosAteOCarroDaFrente
        {
            get => _segundosAteOCarroDaFrente;
            set => _segundosAteOCarroDaFrente = Numeros.Limitar(value, MenorDistancia, MaiorDistancia);
        }
    }
}

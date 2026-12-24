using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace GtaAcessivel
{
    /// <summary>Quem fala a audiodescrição das cenas.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public enum VozDaAudiodescricao
    {
        /// <summary>A voz gravada de cada trecho; o trecho sem gravação sai pelo leitor de tela.</summary>
        Gravada,

        /// <summary>Sempre o leitor de tela.</summary>
        LeitorDeTela,
    }

    /// <summary>Leitura das legendas do jogo, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDasLegendas
    {
        /// <summary>Fala as legendas do jogo assim que aparecem: diálogos, cenas e ligações.</summary>
        public bool Ler { get; set; } = true;

        /// <summary>Fala também os objetivos da missão, que saem no mesmo lugar da tela.</summary>
        public bool LerObjetivos { get; set; } = true;

        /// <summary>Logo depois de um objetivo novo, diz onde fica o alvo dele, pra que lado e com que tecla andar.</summary>
        public bool FalarOndeFicaOObjetivo { get; set; } = true;

        /// <summary>Em missão, liga sozinho o bipe até o alvo do objetivo. Precisa de FalarOndeFicaOObjetivo.</summary>
        public bool BipeAteOObjetivo { get; set; } = true;

        /// <summary>Marca sozinho o destino que o jogo mostra: a próxima missão no mapa ou a rota da missão.</summary>
        public bool MarcarDestinoDoJogo { get; set; } = true;

        /// <summary>Fala a caixa de ajuda do jogo ("Aperte E pra...") assim que ela aparece.</summary>
        public bool LerAjudas { get; set; } = true;

        /// <summary>Fala os avisos grandes da tela: missão concluída, missão falhou, morto e preso.</summary>
        public bool AvisarFimDeMissao { get; set; } = true;

        /// <summary>Lê a tela de falha de missão: o motivo e cada opção com a tecla dela.</summary>
        public bool LerTelaDeFalha { get; set; } = true;

        /// <summary>Nas cenas, diz quem aparece, onde e a hora, e o lugar novo quando a câmera corta.</summary>
        public bool DescreverCenas { get; set; } = true;

        /// <summary>
        /// Nas cenas que têm audiodescrição escrita (por enquanto, as do Prólogo, de Franklin and Lamar, de Repossession, de Complications, de Father/Son, de Chop, de Marriage Counseling, de Daddy's Little Girl, de Friend Request, de Fame or Shame, de The Long Stretch, de Casing the Jewel Store e do fim de The Jewel Store Job), fala o que
        /// acontece na imagem, nas pausas das falas. Nelas, a descrição pelos dados do jogo fica quieta.
        /// </summary>
        public bool Audiodescrever { get; set; } = true;

        /// <summary>A audiodescrição sai na voz gravada, quando o trecho tem uma, ou pelo leitor de tela.</summary>
        public VozDaAudiodescricao VozDaAudiodescricao { get; set; } = VozDaAudiodescricao.Gravada;

        /// <summary>
        /// Enquanto a audiodescrição fala e nenhum personagem fala, a cena anda bem devagar, pra imagem esperar a
        /// descrição. Precisa das legendas do jogo ligadas: é por elas que o mod sabe quando um personagem fala.
        /// </summary>
        public bool CenaEsperaAudiodescricao { get; set; } = true;
    }
}

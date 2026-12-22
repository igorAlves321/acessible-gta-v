using System.Collections.Generic;
using Newtonsoft.Json;

namespace GtaAcessivel
{
    /// <summary>
    /// A audiodescrição escrita de uma cena do jogo: o nome interno dela (o mesmo
    /// que o script da missão pede ao jogo) e o que acontece na imagem, trecho por
    /// trecho, com o segundo em que cada um começa. O texto é nosso, não da Rockstar.
    /// </summary>
    public sealed class RoteiroDaCena
    {
        /// <summary>Nome interno da cena, como "pro_mcs_1".</summary>
        [JsonProperty("nome")]
        public string Nome { get; set; }

        /// <summary>Só pra quem escreve o arquivo: a missão em que a cena passa.</summary>
        [JsonProperty("missao")]
        public string Missao { get; set; }

        /// <summary>Em ordem de tempo, depois de lido.</summary>
        [JsonProperty("trechos")]
        public List<TrechoDaCena> Trechos { get; set; } = new List<TrechoDaCena>();
    }

    /// <summary>Uma frase da audiodescrição e quando ela pode ser dita.</summary>
    public sealed class TrechoDaCena
    {
        /// <summary>
        /// Nome do trecho, único no arquivo ("pro_mcs_1_01"). Dá nome à fala gravada
        /// dele (cenas\audio\pt\pro_mcs_1_01.mp3). Sem ele, o trecho é só falado pelo leitor.
        /// </summary>
        [JsonProperty("id")]
        public string Id { get; set; }

        /// <summary>Segundos desde o começo da cena. A frase sai na primeira pausa das falas depois disso.</summary>
        [JsonProperty("segundo")]
        public double Segundo { get; set; }

        /// <summary>
        /// Numa cena feita de partes emendadas (nome terminado em "_concat"), a parte
        /// (a primeira é 0) que precisa estar tocando. Vazio vale pra qualquer parte.
        /// </summary>
        [JsonProperty("parte")]
        public int? Parte { get; set; }

        [JsonProperty("texto")]
        public string Texto { get; set; }

        public int Milissegundo => (int)(Segundo * 1000);
    }
}

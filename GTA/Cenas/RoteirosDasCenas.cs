using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace GtaAcessivel
{
    /// <summary>
    /// Lê as audiodescrições escritas das cenas, de scripts\GtaAcessivel\cenas\,
    /// um arquivo por idioma ("pt.json"). Sem o arquivo do idioma em uso, nenhuma
    /// cena tem audiodescrição, e a descrição pelos dados do jogo continua valendo.
    /// </summary>
    internal static class RoteirosDasCenas
    {
        private sealed class Arquivo
        {
            [JsonProperty("cenas")]
            public List<RoteiroDaCena> Cenas { get; set; } = new List<RoteiroDaCena>();
        }

        // A voz gravada pode vir nos dois formatos que o NAudio abre sem nada instalado.
        private static readonly string[] FormatosDaVozGravada = { ".mp3", ".wav" };

        public static string CaminhoDo(string pastaDoMod, string idioma) =>
            Path.Combine(pastaDoMod, "cenas", idioma + ".json");

        /// <summary>
        /// A fala gravada do trecho, em cenas\audio\&lt;idioma&gt;\&lt;id&gt;.mp3 (ou .wav),
        /// ou null se o trecho não tem id ou o arquivo não está lá.
        /// </summary>
        public static string VozGravadaDo(string pastaDoMod, string idioma, TrechoDaCena trecho)
        {
            if (string.IsNullOrWhiteSpace(trecho?.Id))
                return null;

            string pasta = Path.Combine(pastaDoMod, "cenas", "audio", idioma);
            return FormatosDaVozGravada
                .Select(formato => Path.Combine(pasta, trecho.Id.Trim() + formato))
                .FirstOrDefault(File.Exists);
        }

        /// <summary>
        /// As cenas do arquivo, por nome em minúsculas, só com os trechos que têm texto,
        /// em ordem de tempo. Vazio se o arquivo não existe. Lança exceção se ele está quebrado.
        /// </summary>
        public static Dictionary<string, RoteiroDaCena> Ler(string caminho)
        {
            var porNome = new Dictionary<string, RoteiroDaCena>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(caminho))
                return porNome;

            Arquivo lido = JsonConvert.DeserializeObject<Arquivo>(File.ReadAllText(caminho)) ?? new Arquivo();
            foreach (RoteiroDaCena cena in lido.Cenas ?? new List<RoteiroDaCena>())
            {
                if (string.IsNullOrWhiteSpace(cena?.Nome))
                    continue;

                cena.Nome = cena.Nome.Trim();
                cena.Trechos = (cena.Trechos ?? new List<TrechoDaCena>())
                    .Where(trecho => trecho != null && !string.IsNullOrWhiteSpace(trecho.Texto))
                    .OrderBy(trecho => trecho.Segundo)
                    .ToList();
                porNome[cena.Nome] = cena;
            }

            return porNome;
        }
    }
}

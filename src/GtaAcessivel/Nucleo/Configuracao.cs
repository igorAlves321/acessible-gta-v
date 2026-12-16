using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace GtaAcessivel.Nucleo
{
    /// <summary>
    /// Configuração do mod, lida de scripts/GtaAcessivel/config.json.
    /// Se o arquivo não existir, é criado com os valores padrão.
    /// </summary>
    public class Configuracao
    {
        /// <summary>Usa a voz do Windows (SAPI) se nenhum leitor de tela estiver aberto.</summary>
        public bool UsarSapiSeNaoHouverLeitor { get; set; } = true;

        /// <summary>Fala uma mensagem quando o mod termina de carregar.</summary>
        public bool AnunciarAoCarregar { get; set; } = true;

        /// <summary>
        /// Teclas de cada ação. O valor é o nome da tecla do Windows Forms
        /// (ex.: "F9", "NumPad5", "L"), com modificadores opcionais separados
        /// por "+" (ex.: "Shift+F9").
        /// </summary>
        public Dictionary<string, string> Teclas { get; set; } = new Dictionary<string, string>
        {
            [Acoes.FalarLocalizacao] = "F9",
            [Acoes.RecarregarConfiguracao] = "Shift+F9",
        };

        public static Configuracao Carregar()
        {
            var padrao = new Configuracao();
            string arquivo = Caminhos.ArquivoDeConfiguracao;

            try
            {
                if (!File.Exists(arquivo))
                {
                    padrao.Salvar();
                    Log.Info("Configuração criada com os valores padrão em " + arquivo);
                    return padrao;
                }

                var lida = JsonConvert.DeserializeObject<Configuracao>(File.ReadAllText(arquivo))
                           ?? padrao;

                // Garante que ações novas tenham tecla mesmo em configs antigas.
                foreach (var par in padrao.Teclas)
                {
                    if (!lida.Teclas.ContainsKey(par.Key))
                        lida.Teclas[par.Key] = par.Value;
                }

                return lida;
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra ler " + arquivo + ". Usando os valores padrão.", ex);
                return padrao;
            }
        }

        public void Salvar()
        {
            try
            {
                Directory.CreateDirectory(Caminhos.PastaDoMod);
                File.WriteAllText(Caminhos.ArquivoDeConfiguracao,
                    JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra salvar a configuração.", ex);
            }
        }
    }

    /// <summary>Nomes das ações usados no config.json.</summary>
    public static class Acoes
    {
        public const string FalarLocalizacao = "FalarLocalizacao";
        public const string RecarregarConfiguracao = "RecarregarConfiguracao";
    }
}

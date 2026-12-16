using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace GtaAcessivel
{
    /// <summary>
    /// Configuração do mod, em Documentos\Rockstar Games\GTA V\ModSettings\gtaAcessivel.json.
    /// Se o arquivo não existir, é criado com os valores padrão.
    /// </summary>
    public class Configuracao
    {
        /// <summary>Usa a voz do Windows (SAPI) se nenhum leitor de tela estiver aberto.</summary>
        public bool UsarSapiSeNaoHouverLeitor { get; set; } = true;

        /// <summary>Fala uma mensagem quando o mod termina de carregar.</summary>
        public bool AnunciarAoCarregar { get; set; } = true;

        /// <summary>
        /// Tecla de cada ação. O valor é o nome da tecla do Windows Forms
        /// (ex.: "NumPad0", "F9", "L"), com Ctrl, Shift ou Alt opcionais
        /// separados por "+" (ex.: "Ctrl+NumPad0").
        /// </summary>
        public Dictionary<string, string> Teclas { get; set; } = new Dictionary<string, string>
        {
            [Acoes.FalarLocalizacao] = "NumPad0",
            [Acoes.FalarDataEHora] = "Ctrl+NumPad0",
            [Acoes.LigarDesligarTeclas] = "Ctrl+NumPad2",
            [Acoes.RecarregarConfiguracao] = "Ctrl+Shift+NumPad0",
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

                var lida = JsonConvert.DeserializeObject<Configuracao>(File.ReadAllText(arquivo)) ?? padrao;

                // Ações novas ganham a tecla padrão mesmo em arquivos antigos.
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
                Directory.CreateDirectory(Caminhos.PastaDeConfiguracao);
                File.WriteAllText(Caminhos.ArquivoDeConfiguracao,
                    JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra salvar a configuração.", ex);
            }
        }
    }

    /// <summary>Nomes das ações, os mesmos usados no arquivo de configuração.</summary>
    public static class Acoes
    {
        public const string FalarLocalizacao = "FalarLocalizacao";
        public const string FalarDataEHora = "FalarDataEHora";
        public const string LigarDesligarTeclas = "LigarDesligarTeclas";
        public const string RecarregarConfiguracao = "RecarregarConfiguracao";
    }
}

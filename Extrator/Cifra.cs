using System;
using System.Security.Cryptography;

namespace GtaAcessivel.Extrator
{
    /// <summary>
    /// As duas criptografias dos .rpf do GTA V: AES-256 simples e a "NG", uma
    /// cifra da Rockstar feita de tabelas. As duas trabalham em blocos de 16
    /// bytes; o que sobra no fim (menos de 16 bytes) não é criptografado.
    /// </summary>
    internal static class Cifra
    {
        public static byte[] DecifrarAes(byte[] dados, byte[] chave)
        {
            var saida = (byte[])dados.Clone();
            int tamanhoCifrado = dados.Length - dados.Length % 16;
            if (tamanhoCifrado == 0)
                return saida;

            using (var aes = Aes.Create())
            {
                aes.Key = chave;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var decifrador = aes.CreateDecryptor())
                    decifrador.TransformBlock(dados, 0, tamanhoCifrado, saida, 0);
            }

            return saida;
        }

        /// <summary>
        /// Decifra com a cifra NG. A chave usada depende do nome do arquivo e
        /// do tamanho dele, e é escolhida entre as 101 chaves do jogo.
        /// </summary>
        public static byte[] DecifrarNg(byte[] dados, ChavesDoJogo chaves, string nome, uint tamanho)
        {
            uint[] chave = chaves.ChavesNg[IndiceDaChaveNg(nome, tamanho)];
            var saida = (byte[])dados.Clone();
            var bloco = new byte[16];

            for (int inicio = 0; inicio + 16 <= dados.Length; inicio += 16)
            {
                Buffer.BlockCopy(dados, inicio, bloco, 0, 16);
                DecifrarBlocoNg(bloco, chave, chaves.TabelasNg);
                Buffer.BlockCopy(bloco, 0, saida, inicio, 16);
            }

            return saida;
        }

        private static int IndiceDaChaveNg(string nome, uint tamanho)
        {
            uint hash = HashJenkins(nome.ToLowerInvariant());
            return (int)(unchecked(hash + tamanho + (101 - 40)) % 101);
        }

        /// <summary>17 rodadas: as duas primeiras e a última de um tipo, as do meio de outro.</summary>
        private static void DecifrarBlocoNg(byte[] bloco, uint[] chave, uint[][][] tabelas)
        {
            for (int rodada = 0; rodada < 17; rodada++)
            {
                bool rodadaSimples = rodada < 2 || rodada == 16;
                RodadaNg(bloco, chave, rodada * 4, tabelas[rodada], rodadaSimples);
            }
        }

        // Na rodada simples, cada palavra de saída usa 4 bytes seguidos da
        // entrada. Na outra, os bytes vêm espalhados pelas 4 palavras.
        private static readonly int[,] BytesDaRodadaSimples =
        {
            { 0, 1, 2, 3 }, { 4, 5, 6, 7 }, { 8, 9, 10, 11 }, { 12, 13, 14, 15 },
        };

        private static readonly int[,] BytesDaRodadaMisturada =
        {
            { 0, 7, 10, 13 }, { 1, 4, 11, 14 }, { 2, 5, 8, 15 }, { 3, 6, 9, 12 },
        };

        private static void RodadaNg(byte[] bloco, uint[] chave, int inicioDaChave, uint[][] tabela, bool simples)
        {
            var origem = simples ? BytesDaRodadaSimples : BytesDaRodadaMisturada;
            var palavras = new uint[4];

            for (int p = 0; p < 4; p++)
            {
                uint valor = chave[inicioDaChave + p];
                for (int b = 0; b < 4; b++)
                {
                    int indiceDoByte = origem[p, b];
                    valor ^= tabela[indiceDoByte][bloco[indiceDoByte]];
                }
                palavras[p] = valor;
            }

            for (int p = 0; p < 4; p++)
            {
                bloco[p * 4] = (byte)palavras[p];
                bloco[p * 4 + 1] = (byte)(palavras[p] >> 8);
                bloco[p * 4 + 2] = (byte)(palavras[p] >> 16);
                bloco[p * 4 + 3] = (byte)(palavras[p] >> 24);
            }
        }

        /// <summary>Hash "one at a time" de Bob Jenkins, o mesmo que o jogo usa nos nomes.</summary>
        public static uint HashJenkins(string texto)
        {
            uint hash = 0;
            foreach (char c in texto)
            {
                unchecked
                {
                    hash += (byte)c;
                    hash += hash << 10;
                    hash ^= hash >> 6;
                }
            }

            unchecked
            {
                hash += hash << 3;
                hash ^= hash >> 11;
                hash += hash << 15;
            }

            return hash;
        }
    }
}

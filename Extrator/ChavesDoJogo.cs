using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace GtaAcessivel.Extrator
{
    /// <summary>
    /// Chaves de criptografia dos arquivos .rpf, achadas dentro do GTA5.exe do
    /// jogador. Cada chave é procurada pela impressão digital (SHA-1) que ela
    /// tem que ter: o programa olha cada pedaço do exe do tamanho da chave e
    /// compara a impressão. As chaves ficam só na memória, nunca são salvas.
    /// </summary>
    internal sealed class ChavesDoJogo
    {
        public byte[] ChaveAes { get; private set; }

        /// <summary>101 chaves NG de 272 bytes, como 68 números de 32 bits cada.</summary>
        public uint[][] ChavesNg { get; private set; }

        /// <summary>17 tabelas, cada uma com 16 tabelas de 256 números.</summary>
        public uint[][][] TabelasNg { get; private set; }

        public bool TemNg => ChavesNg != null && TabelasNg != null;

        /// <summary>
        /// Procura as chaves no exe. Tenta primeiro só em posições alinhadas
        /// (rápido) e, se faltar alguma, em todas as posições (lento).
        /// Devolve o que achou; o que faltar fica null.
        /// </summary>
        public static ChavesDoJogo Procurar(byte[] exe, Action<string> avisar)
        {
            var chaves = new ChavesDoJogo();

            foreach (int passo in new[] { 16, 4, 1 })
            {
                if (passo == 1)
                    avisar("Ainda faltam chaves. Procurando byte por byte, isso pode levar alguns minutos.");

                if (chaves.ChaveAes == null)
                {
                    var achadas = ProcurarHashes(exe, new[] { HashesDasChaves.ChaveAes }, 32, passo);
                    chaves.ChaveAes = achadas[0];
                }

                if (chaves.ChavesNg == null)
                {
                    var achadas = ProcurarHashes(exe, HashesDasChaves.ChavesNg, 272, passo);
                    if (Array.TrueForAll(achadas, a => a != null))
                        chaves.ChavesNg = Array.ConvertAll(achadas, ParaNumeros);
                }

                if (chaves.TabelasNg == null)
                {
                    var achadas = ProcurarHashes(exe, HashesDasChaves.TabelasNg, 1024, passo);
                    if (Array.TrueForAll(achadas, a => a != null))
                        chaves.TabelasNg = MontarTabelas(achadas);
                }

                if (chaves.ChaveAes != null && chaves.TemNg)
                    break;
            }

            return chaves;
        }

        /// <summary>
        /// Para cada hash, o primeiro pedaço do exe (de tamanho fixo) cuja
        /// impressão SHA-1 é igual a ele. Roda em paralelo nos núcleos do PC.
        /// </summary>
        internal static byte[][] ProcurarHashes(byte[] dados, string[] hashesHex, int tamanho, int passo)
        {
            // Índice pelos 8 primeiros bytes do hash, pra comparar rápido.
            var indice = new Dictionary<ulong, List<int>>();
            var hashes = new byte[hashesHex.Length][];
            for (int i = 0; i < hashesHex.Length; i++)
            {
                hashes[i] = DeHex(hashesHex[i]);
                ulong chave = BitConverter.ToUInt64(hashes[i], 0);
                if (!indice.TryGetValue(chave, out var lista))
                    indice[chave] = lista = new List<int>();
                lista.Add(i);
            }

            var achados = new byte[hashesHex.Length][];
            int faltam = hashesHex.Length;
            int ultimaPosicao = dados.Length - tamanho;
            if (ultimaPosicao < 0)
                return achados;

            int totalDePosicoes = ultimaPosicao / passo + 1;
            int pedacos = Environment.ProcessorCount * 8;
            int porPedaco = (totalDePosicoes + pedacos - 1) / pedacos;

            Parallel.For(0, pedacos, () => SHA1.Create(), (p, estado, sha) =>
            {
                long inicio = (long)p * porPedaco;
                long fim = Math.Min(totalDePosicoes, inicio + porPedaco);
                for (long n = inicio; n < fim; n++)
                {
                    if (Volatile.Read(ref faltam) == 0)
                        break;

                    int posicao = (int)(n * passo);
                    byte[] hash = sha.ComputeHash(dados, posicao, tamanho);
                    if (!indice.TryGetValue(BitConverter.ToUInt64(hash, 0), out var candidatos))
                        continue;

                    foreach (int i in candidatos)
                    {
                        if (!Iguais(hash, hashes[i]))
                            continue;

                        var pedaco = new byte[tamanho];
                        Buffer.BlockCopy(dados, posicao, pedaco, 0, tamanho);
                        if (Interlocked.CompareExchange(ref achados[i], pedaco, null) == null)
                            Interlocked.Decrement(ref faltam);
                    }
                }

                return sha;
            }, sha => sha.Dispose());

            return achados;
        }

        private static uint[] ParaNumeros(byte[] bytes)
        {
            var numeros = new uint[bytes.Length / 4];
            for (int i = 0; i < numeros.Length; i++)
                numeros[i] = BitConverter.ToUInt32(bytes, i * 4);
            return numeros;
        }

        private static uint[][][] MontarTabelas(byte[][] pedacos)
        {
            // As 272 tabelas de 1 KB vêm em ordem: 17 grupos de 16.
            var tabelas = new uint[17][][];
            for (int i = 0; i < 17; i++)
            {
                tabelas[i] = new uint[16][];
                for (int j = 0; j < 16; j++)
                    tabelas[i][j] = ParaNumeros(pedacos[i * 16 + j]);
            }
            return tabelas;
        }

        private static byte[] DeHex(string hex)
        {
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }

        private static bool Iguais(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i])
                    return false;
            return true;
        }
    }
}

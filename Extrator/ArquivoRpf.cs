using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace GtaAcessivel.Extrator
{
    /// <summary>
    /// Leitor de arquivos .rpf do GTA V (formato RPF7), só o necessário pra
    /// achar e tirar um arquivo comum de dentro deles, inclusive de .rpf que
    /// estão dentro de outro .rpf.
    ///
    /// Formato: cabeçalho de 16 bytes ("RPF7", número de entradas, tamanho da
    /// lista de nomes, tipo de criptografia), depois as entradas (16 bytes
    /// cada) e a lista de nomes. Entradas e nomes podem vir criptografados.
    /// Os dados dos arquivos ficam em blocos de 512 bytes.
    /// </summary>
    internal sealed class ArquivoRpf
    {
        private const uint AssinaturaRpf7 = 0x52504637;
        private const uint CriptografiaAberta = 0x4E45504F;
        private const uint CriptografiaAes = 0x0FFFFFF9;
        private const uint CriptografiaNg = 0x0FEFFFFF;

        private readonly Stream _fluxo;
        private readonly long _inicio;
        private readonly ChavesDoJogo _chaves;
        private readonly uint _criptografia;
        private readonly List<Entrada> _entradas = new List<Entrada>();

        public string Caminho { get; }

        private sealed class Entrada
        {
            public string Nome;
            public bool EhPasta;
            public int PrimeiroFilho;
            public int QuantosFilhos;
            public bool EhRecurso;
            public long Bloco;
            public uint TamanhoGuardado;
            public uint TamanhoReal;
            public bool Criptografado;
        }

        private ArquivoRpf(Stream fluxo, long inicio, string caminho, ChavesDoJogo chaves, uint criptografia)
        {
            _fluxo = fluxo;
            _inicio = inicio;
            Caminho = caminho;
            _chaves = chaves;
            _criptografia = criptografia;
        }

        /// <summary>
        /// Abre um .rpf que começa em "inicio" no fluxo. "nome" é o nome do
        /// arquivo (ex.: update.rpf) e "tamanho" o tamanho dele: os dois
        /// escolhem a chave NG.
        /// </summary>
        public static ArquivoRpf Abrir(Stream fluxo, long inicio, string nome, uint tamanho, string caminho, ChavesDoJogo chaves)
        {
            byte[] cabecalho = Ler(fluxo, inicio, 16);
            if (BitConverter.ToUInt32(cabecalho, 0) != AssinaturaRpf7)
                throw new InvalidDataException(caminho + " não é um arquivo RPF7.");

            int quantasEntradas = BitConverter.ToInt32(cabecalho, 4);
            int tamanhoDosNomes = BitConverter.ToInt32(cabecalho, 8);
            uint criptografia = BitConverter.ToUInt32(cabecalho, 12);

            byte[] entradas = Ler(fluxo, inicio + 16, quantasEntradas * 16);
            byte[] nomes = Ler(fluxo, inicio + 16 + quantasEntradas * 16, tamanhoDosNomes);

            var rpf = new ArquivoRpf(fluxo, inicio, caminho, chaves, criptografia);
            entradas = rpf.Decifrar(entradas, nome, tamanho, caminho);
            nomes = rpf.Decifrar(nomes, nome, tamanho, caminho);

            for (int i = 0; i < quantasEntradas; i++)
                rpf._entradas.Add(LerEntrada(entradas, i * 16, nomes));

            if (rpf._entradas.Count == 0 || !rpf._entradas[0].EhPasta)
                throw new InvalidDataException("Não consegui ler o índice de " + caminho + ". A chave de criptografia pode estar errada.");

            return rpf;
        }

        private static Entrada LerEntrada(byte[] dados, int pos, byte[] nomes)
        {
            uint segundaPalavra = BitConverter.ToUInt32(dados, pos + 4);
            var entrada = new Entrada();

            if (segundaPalavra == 0x7FFFFF00)
            {
                entrada.EhPasta = true;
                entrada.Nome = LerNome(nomes, (int)BitConverter.ToUInt32(dados, pos));
                entrada.PrimeiroFilho = (int)BitConverter.ToUInt32(dados, pos + 8);
                entrada.QuantosFilhos = (int)BitConverter.ToUInt32(dados, pos + 12);
                return entrada;
            }

            entrada.Nome = LerNome(nomes, BitConverter.ToUInt16(dados, pos));
            entrada.TamanhoGuardado = (uint)(dados[pos + 2] | dados[pos + 3] << 8 | dados[pos + 4] << 16);
            entrada.Bloco = (dados[pos + 5] | dados[pos + 6] << 8 | dados[pos + 7] << 16) & 0x7FFFFF;
            entrada.EhRecurso = (segundaPalavra & 0x80000000) != 0;

            if (!entrada.EhRecurso)
            {
                entrada.TamanhoReal = BitConverter.ToUInt32(dados, pos + 8);
                entrada.Criptografado = BitConverter.ToUInt32(dados, pos + 12) == 1;
            }

            return entrada;
        }

        private static string LerNome(byte[] nomes, int pos)
        {
            if (pos < 0 || pos >= nomes.Length)
                return "";
            int fim = Array.IndexOf(nomes, (byte)0, pos);
            if (fim < 0)
                fim = nomes.Length;
            return Encoding.ASCII.GetString(nomes, pos, fim - pos);
        }

        /// <summary>
        /// Procura arquivos com esse nome em todas as pastas, entrando nos .rpf
        /// de dentro. Devolve o caminho completo e o conteúdo de cada um.
        /// </summary>
        public IEnumerable<KeyValuePair<string, byte[]>> Procurar(string nomeProcurado, Action<string> avisar)
        {
            return ProcurarNaPasta(0, Caminho, nomeProcurado, avisar);
        }

        private IEnumerable<KeyValuePair<string, byte[]>> ProcurarNaPasta(int indiceDaPasta, string caminho, string nomeProcurado, Action<string> avisar)
        {
            var pasta = _entradas[indiceDaPasta];
            for (int i = pasta.PrimeiroFilho; i < pasta.PrimeiroFilho + pasta.QuantosFilhos && i < _entradas.Count; i++)
            {
                var entrada = _entradas[i];
                string caminhoDoItem = caminho + "\\" + entrada.Nome;

                if (entrada.EhPasta)
                {
                    foreach (var achado in ProcurarNaPasta(i, caminhoDoItem, nomeProcurado, avisar))
                        yield return achado;
                    continue;
                }

                if (entrada.EhRecurso)
                    continue;

                if (string.Equals(entrada.Nome, nomeProcurado, StringComparison.OrdinalIgnoreCase))
                {
                    yield return new KeyValuePair<string, byte[]>(caminhoDoItem, LerArquivo(entrada, caminhoDoItem));
                    continue;
                }

                if (entrada.Nome.EndsWith(".rpf", StringComparison.OrdinalIgnoreCase))
                {
                    ArquivoRpf interno = null;
                    try
                    {
                        uint tamanho = entrada.TamanhoGuardado > 0 ? entrada.TamanhoGuardado : entrada.TamanhoReal;
                        interno = Abrir(_fluxo, _inicio + entrada.Bloco * 512, entrada.Nome, tamanho, caminhoDoItem, _chaves);
                    }
                    catch (Exception ex)
                    {
                        avisar("Pulei " + caminhoDoItem + ": " + ex.Message);
                    }

                    if (interno == null)
                        continue;

                    foreach (var achado in interno.Procurar(nomeProcurado, avisar))
                        yield return achado;
                }
            }
        }

        private byte[] LerArquivo(Entrada entrada, string caminho)
        {
            bool comprimido = entrada.TamanhoGuardado > 0;
            int tamanho = (int)(comprimido ? entrada.TamanhoGuardado : entrada.TamanhoReal);
            byte[] dados = Ler(_fluxo, _inicio + entrada.Bloco * 512, tamanho);

            if (entrada.Criptografado)
                dados = Decifrar(dados, entrada.Nome, entrada.TamanhoReal, caminho);

            if (comprimido && entrada.TamanhoGuardado < entrada.TamanhoReal)
            {
                using (var entradaComprimida = new MemoryStream(dados))
                using (var descompressor = new DeflateStream(entradaComprimida, CompressionMode.Decompress))
                using (var saida = new MemoryStream((int)entrada.TamanhoReal))
                {
                    descompressor.CopyTo(saida);
                    dados = saida.ToArray();
                }
            }

            return dados;
        }

        private byte[] Decifrar(byte[] dados, string nome, uint tamanho, string caminho)
        {
            switch (_criptografia)
            {
                case 0:
                case CriptografiaAberta:
                    return dados;

                case CriptografiaAes:
                    if (_chaves.ChaveAes == null)
                        throw new InvalidOperationException(caminho + " usa criptografia AES, e não achei essa chave no GTA5.exe.");
                    return Cifra.DecifrarAes(dados, _chaves.ChaveAes);

                default:
                    // CriptografiaNg e qualquer outro valor: o jogo trata como NG.
                    if (!_chaves.TemNg)
                        throw new InvalidOperationException(caminho + " usa criptografia NG, e não achei essas chaves no GTA5.exe.");
                    return Cifra.DecifrarNg(dados, _chaves, nome, tamanho);
            }
        }

        private static byte[] Ler(Stream fluxo, long posicao, int tamanho)
        {
            if (tamanho < 0 || posicao < 0 || posicao + tamanho > fluxo.Length)
                throw new InvalidDataException("Posição fora do arquivo.");

            var dados = new byte[tamanho];
            fluxo.Position = posicao;
            int lidos = 0;
            while (lidos < tamanho)
            {
                int n = fluxo.Read(dados, lidos, tamanho - lidos);
                if (n <= 0)
                    throw new EndOfStreamException();
                lidos += n;
            }
            return dados;
        }
    }
}

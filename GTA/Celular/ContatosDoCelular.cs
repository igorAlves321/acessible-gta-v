using System.Collections.Generic;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Os contatos, na ordem em que o jogo montou a lista, com o menu de cada um e
    /// o teclado de discar. No fim da história, o jogo usa esta mesma tela pra
    /// escolha do final.
    /// </summary>
    internal sealed class ContatosDoCelular : ListaDoCelular
    {
        private const int TotalDeContatos = 223;
        private const int FimDaLista = 222;
        private const int TamanhoDoContato = 29;
        private const int CampoDoNome = 3;
        private const int CampoDoNumeroDeAmigo = 11;

        // O jogo liga esta marca ao abrir o teclado de discar e desliga no menu do contato.
        private const int MarcaDoTeclado = 17;

        private const int MarcasDaEscolhaFinal = 9503;
        private const int MarcaDaEscolhaFinal = 0;
        private const string ChaveDeTemCerteza = "CELL_249";

        private const string ChaveDeCancelar = "CELL_269";
        private const int LinhaDoNao = 1;
        private static readonly string[] CancelarSimOuNao = { "CELL_270", "CELL_271" };

        private static readonly string[] Teclado =
            { "1", "2", "3", "4", "5", "6", "7", "8", "9", "Asterisco", "0", "Jogo da velha" };

        // O contato de cada final, e o texto que aparece no lugar do nome dele.
        private static readonly Dictionary<int, string> Finais = new Dictionary<int, string>
        {
            [2] = "CELL_7001",
            [0] = "CELL_7002",
            [12] = "CELL_7003",
        };

        // O jogo não diz que perguntou se é pra cancelar mesmo: quem sabe é a tecla.
        private bool _confirmandoCancelamento;

        public override bool DaPraLer =>
            MemoriaDoCelular.Global(MemoriaDoCelular.Contatos).ListaTem(TotalDeContatos)
            && MemoriaDoCelular.Global(MemoriaDoCelular.OrdemDosContatos).Inteiro() >= FimDaLista;

        public override bool AbreSemMudarDeEstado => EscolhendoOFinal;

        private static bool EscolhendoOFinal =>
            MemoriaDoCelular.Global(MarcasDaEscolhaFinal).IsBitSet(MarcaDaEscolhaFinal);

        private static bool NoTeclado =>
            MemoriaDoCelular.Global(MemoriaDoCelular.Teclado).IsBitSet(MarcaDoTeclado);

        private IReadOnlyList<string> OpcoesDoMenu => _confirmandoCancelamento
            ? (IReadOnlyList<string>)CancelarSimOuNao
            : MenuDoContato.Opcoes(MemoriaDoCelular.ContatoEscolhido);

        public override string Linha(int linha)
        {
            if (linha >= FimDaLista)
                return null;

            int contato = MemoriaDoCelular.Global(MemoriaDoCelular.OrdemDosContatos).GetArrayItem(linha, 1).Inteiro();
            if (EscolhendoOFinal)
                return Finais.TryGetValue(contato, out string final) ? TextoDoJogo.DaChave(final) : null;

            return Nome(contato);
        }

        public override string Conteudo(int linha)
        {
            string final = EscolhendoOFinal ? Linha(linha) : null;
            return final == null
                ? null
                : ChamadaDoCelular.ComSimENao(final + ". " + (TextoDoJogo.DaChave(ChaveDeTemCerteza) ?? Texto.De("Tem certeza?")));
        }

        public override void AoAbrirLinha() => _confirmandoCancelamento = false;

        public override string LinhaDeDentro(int linhaDeFora, int linha)
        {
            if (NoTeclado)
                return linha < Teclado.Length ? NomeDaTecla(Teclado[linha]) : null;

            IReadOnlyList<string> opcoes = OpcoesDoMenu;
            return linha < opcoes.Count ? TextoDoJogo.DaChave(opcoes[linha]) : null;
        }

        public override string TrocarMenuDeDentro(int linha)
        {
            if (NoTeclado)
                return null;

            if (_confirmandoCancelamento)
            {
                if (linha != LinhaDoNao)
                    return null;

                _confirmandoCancelamento = false;
                return Nome(MemoriaDoCelular.ContatoEscolhido);
            }

            IReadOnlyList<string> opcoes = OpcoesDoMenu;
            if (linha >= opcoes.Count || opcoes[linha] != MenuDoContato.ChaveDeCancelarEncontro)
                return null;

            _confirmandoCancelamento = true;
            return TextoDoJogo.DaChave(ChaveDeCancelar) ?? Texto.De("Tem certeza?");
        }

        private static string NomeDaTecla(string tecla) => tecla.Length == 1 ? tecla : Texto.De(tecla);

        /// <summary>O nome de um contato, ou null se o número não é de nenhum.</summary>
        public static string Nome(int contato) =>
            contato < 0 || contato >= FimDaLista ? null : TextoDoJogo.DaChave(ChaveDoNome(contato));

        public static string ChaveDoNome(int contato) => Ficha(contato).Campo(CampoDoNome).Texto();

        /// <summary>O número do contato na tabela de amizades. Quem não sai com ninguém tem um que não está nela.</summary>
        public static int NumeroDeAmigo(int contato) => Ficha(contato).Campo(CampoDoNumeroDeAmigo).Inteiro();

        private static GlobalVariable Ficha(int contato) =>
            MemoriaDoCelular.Global(MemoriaDoCelular.Contatos).GetArrayItem(contato, TamanhoDoContato);
    }
}

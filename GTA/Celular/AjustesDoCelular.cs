using System;
using System.Collections.Generic;
using System.Linq;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Os ajustes do celular (toque, tema...) e as escolhas de cada um.</summary>
    internal sealed class AjustesDoCelular : ListaDoCelular
    {
        private const int TotalDeDonos = 4;
        private const int TamanhoDoDono = 2811;
        private const int TamanhoDoAjuste = 281;
        private const int AjustesNaTela = 9;
        private const int EscolhasNaTela = 19;

        private const int CampoDoNome = 2;
        private const int CampoDasEscolhas = 7;
        private const int TamanhoDaEscolha = 4;
        private const int CampoDaOrdemDasEscolhas = 84;
        private const int CampoDasEscolhasVisiveis = 124;
        private const int CampoDaEscolhaAtual = 259;
        private const int CampoVisivel = 280;

        private const int TamanhoDoAparelho = 20;
        private const int CampoDoModeloDoAparelho = 7;
        private const int AparelhoSemTema = 2;

        public override bool DaPraLer =>
            MemoriaDoCelular.Global(MemoriaDoCelular.Ajustes).ListaTem(TotalDeDonos);

        public override string Linha(int linha)
        {
            GlobalVariable? ajuste = NaLinha(linha);
            if (ajuste == null)
                return null;

            string nome = TextoDoJogo.DaChave(ajuste.Value.Campo(CampoDoNome).Texto());
            string atual = NomeDaEscolha(ajuste.Value, ajuste.Value.Campo(CampoDaEscolhaAtual).Inteiro());
            return nome == null || atual == null ? nome : nome + ": " + atual;
        }

        public override string LinhaDeDentro(int linhaDeFora, int linha)
        {
            GlobalVariable? ajuste = NaLinha(linhaDeFora);
            if (ajuste == null)
                return null;

            List<int> escolhas = EmOrdem(EscolhasNaTela,
                i => ajuste.Value.Campo(CampoDasEscolhasVisiveis).GetArrayItem(i, 1).Inteiro() == 1,
                i => ajuste.Value.Campo(CampoDaOrdemDasEscolhas).GetArrayItem(i, 1).Inteiro());
            if (linha >= escolhas.Count)
                return null;

            string nome = NomeDaEscolha(ajuste.Value, escolhas[linha]);
            bool escolhida = ajuste.Value.Campo(CampoDaEscolhaAtual).Inteiro() == escolhas[linha];
            return nome == null || !escolhida ? nome : Texto.De("{0}, atual", nome);
        }

        private static GlobalVariable? NaLinha(int linha)
        {
            GlobalVariable doDono = MemoriaDoCelular.Global(MemoriaDoCelular.Ajustes)
                .GetArrayItem(MemoriaDoCelular.Dono, TamanhoDoDono);
            List<int> ajustes = EmOrdem(AjustesNaTela,
                i => !EscondidoNesteAparelho(i) && Ajuste(doDono, i).Campo(CampoVisivel).Inteiro() == 1,
                i => Ajuste(doDono, i).Inteiro());
            return linha < ajustes.Count ? Ajuste(doDono, ajustes[linha]) : (GlobalVariable?)null;
        }

        private static GlobalVariable Ajuste(GlobalVariable doDono, int indice) =>
            doDono.GetArrayItem(indice, TamanhoDoAjuste);

        /// <summary>O ajuste 5 só existe no Online, e um dos aparelhos também não tem o 4.</summary>
        private static bool EscondidoNesteAparelho(int ajuste)
        {
            int modelo = MemoriaDoCelular.Aparelhos
                .GetArrayItem(MemoriaDoCelular.Dono, TamanhoDoAparelho).Campo(CampoDoModeloDoAparelho).Inteiro();
            return ajuste == 5 || (ajuste == 4 && modelo == AparelhoSemTema);
        }

        private static string NomeDaEscolha(GlobalVariable ajuste, int escolha)
        {
            return escolha < 0 || escolha >= EscolhasNaTela
                ? null
                : TextoDoJogo.DaChave(ajuste.Campo(CampoDasEscolhas).GetArrayItem(escolha, TamanhoDaEscolha).Texto());
        }

        private static List<int> EmOrdem(int total, Func<int, bool> aparece, Func<int, int> ordem) =>
            Enumerable.Range(0, total).Where(aparece).OrderBy(ordem).ToList();
    }
}

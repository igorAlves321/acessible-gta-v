using System;
using System.Collections.Generic;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O menu que alguns contatos abrem antes de ligar (ligar, sair juntos,
    /// cancelar o encontro). O jogo não guarda a lista pronta, então ela é montada
    /// aqui com as mesmas condições do appcontacts.c.
    /// </summary>
    internal static class MenuDoContato
    {
        public const string ChaveDeCancelarEncontro = "CELL_222";
        private const string ChaveDeLigar = "CELL_208";
        private const string ChaveDeSairJuntos = "CELL_209";

        private const int OpcoesEspeciais = 9340;
        private const int TotalDeEspeciais = 4;
        private const int TamanhoDaEspecial = 16;
        private const int CampoDaChaveEspecial = 8;
        private const string SemOpcaoEspecial = "CELL_SFUN_NULL";

        private const int CampoDasConversas = 7697;
        private const int TamanhoDaConversa = 15;
        private const int CampoDoTotalDaFila = 136;
        private const int CampoDaSegundaFila = 199;
        private const int CampoDoTotalDaSegundaFila = 650;
        private const int CampoDoContatoDaConversa = 6;
        private const int CampoDasMarcasDaConversa = 1;
        private const int MarcaLigarPraOuvir = 7;

        private const int MissoesAtivas = 93213;
        private const int TotalDeMissoesAtivas = 7;
        private const int TamanhoDaMissaoAtiva = 5;
        private const int MissaoDoLugar = 80608;
        private const int CampoDaMissaoDoLugar = 109;
        private const int TamanhoDoLugar = 4;
        private const int FichasDasMissoes = 93249;
        private const int TamanhoDaFicha = 34;
        private const int CampoDosContatosDaMissao = 12;

        private const int Amizades = 98317;
        private const int TamanhoDaAmizade = 2;
        private const int AmizadeLivre = 0;
        private const int EncontroMarcado = 3;
        private const int EncontroAcontecendo = 4;

        private const int CampoDasMissoesFeitas = 9094 + 330;
        private const int TamanhoDaMissaoFeita = 6;
        private const int MissaoQueSeparaMichaelEFranklin = 90;
        private const int MissaoQueJuntaMichaelEFranklin = 20;

        // Com o jogador em missão ou atividade, ninguém sai com ele.
        private static readonly int[] ComTempoLivre = { 5, 15 };

        private const int Michael = 0;
        private const int Franklin = 1;
        private const int Trevor = 2;

        // Qual marca da missão é de cada contato que pode estar nela.
        private static readonly Dictionary<int, int> MarcaNaMissao = new Dictionary<int, int>
        {
            [Michael] = 1,
            [Franklin] = 2,
            [Trevor] = 4,
            [19] = 8,
            [14] = 16,
            [17] = 32,
        };

        // Pelos números de amigo, com o protagonista primeiro: o lugar da amizade.
        private static readonly Dictionary<Tuple<int, int>, int> LugarDaAmizade = new Dictionary<Tuple<int, int>, int>
        {
            [Tuple.Create(Michael, Franklin)] = 0,
            [Tuple.Create(Franklin, Trevor)] = 1,
            [Tuple.Create(Michael, Trevor)] = 2,
            [Tuple.Create(Franklin, 3)] = 3,
            [Tuple.Create(Trevor, 3)] = 4,
            [Tuple.Create(Michael, 4)] = 5,
            [Tuple.Create(Franklin, 4)] = 6,
            [Tuple.Create(Trevor, 4)] = 7,
            [Tuple.Create(Michael, 5)] = 8,
        };

        /// <summary>As chaves de texto das opções, na ordem da tela.</summary>
        public static List<string> Opcoes(int contato)
        {
            var opcoes = new List<string>();
            string especial = Especial(contato);
            if (especial != null)
                opcoes.Add(especial);
            if (TemConversaEsperando(contato))
                opcoes.Add(ChaveDeLigar);

            string encontro = Encontro(contato);
            if (encontro != null)
                opcoes.Add(encontro);
            return opcoes;
        }

        /// <summary>Nos golpes, alguns contatos ganham uma opção da missão ("Mark Getaway Location").</summary>
        private static string Especial(int contato)
        {
            GlobalVariable especiais = MemoriaDoCelular.Global(OpcoesEspeciais);
            if (!especiais.ListaTem(TotalDeEspeciais))
                return null;

            string nome = ContatosDoCelular.ChaveDoNome(contato);
            string achada = null;
            for (int i = 0; i < TotalDeEspeciais; i++)
            {
                GlobalVariable opcao = especiais.GetArrayItem(i, TamanhoDaEspecial);
                string chave = opcao.Campo(CampoDaChaveEspecial).Texto();
                if (opcao.Texto() == nome && chave != SemOpcaoEspecial)
                    achada = chave;
            }

            return achada;
        }

        private static bool TemConversaEsperando(int contato)
        {
            if (EstaNumaMissaoAtiva(contato))
                return false;

            GlobalVariable conversas = MemoriaDoCelular.Salvos(CampoDasConversas);
            return TemConversa(conversas.Campo(CampoDaSegundaFila), conversas.Campo(CampoDoTotalDaSegundaFila).Inteiro(),
                    conversa => DoContato(conversa, contato))
                || TemConversa(conversas, conversas.Campo(CampoDoTotalDaFila).Inteiro(),
                    conversa => DoContato(conversa, contato)
                        && conversa.Campo(CampoDasMarcasDaConversa).IsBitSet(MarcaLigarPraOuvir));
        }

        private static bool TemConversa(GlobalVariable fila, int total, Func<GlobalVariable, bool> serve)
        {
            for (int i = 0; i < total; i++)
            {
                if (serve(fila.GetArrayItem(i, TamanhoDaConversa)))
                    return true;
            }

            return false;
        }

        private static bool DoContato(GlobalVariable conversa, int contato) =>
            conversa.Campo(CampoDoContatoDaConversa).Inteiro() == contato;

        private static bool EstaNumaMissaoAtiva(int contato)
        {
            if (!MarcaNaMissao.TryGetValue(contato, out int marca))
                return false;

            for (int i = 0; i < TotalDeMissoesAtivas; i++)
            {
                int lugar = MemoriaDoCelular.Global(MissoesAtivas).GetArrayItem(i, TamanhoDaMissaoAtiva).Inteiro();
                if (lugar < 0)
                    continue;

                int missao = MemoriaDoCelular.Global(MissaoDoLugar).Campo(CampoDaMissaoDoLugar)
                    .GetArrayItem(lugar, TamanhoDoLugar).Inteiro();
                if (missao >= 0 && (MemoriaDoCelular.Global(FichasDasMissoes).GetArrayItem(missao, TamanhoDaFicha)
                        .Campo(CampoDosContatosDaMissao).Inteiro() & marca) != 0)
                    return true;
            }

            return false;
        }

        /// <summary>Sair juntos, cancelar o encontro marcado, ou null se não dá pra nenhum dos dois.</summary>
        private static string Encontro(int contato)
        {
            int dono = MemoriaDoCelular.Dono;
            if (contato == dono || Array.IndexOf(ComTempoLivre, MemoriaDoCelular.OQueOJogadorFaz) < 0)
                return null;

            int amigo = ContatosDoCelular.NumeroDeAmigo(contato);
            int eu = ContatosDoCelular.NumeroDeAmigo(dono);
            if (!LugarDaAmizade.TryGetValue(Tuple.Create(eu, amigo), out int lugar)
                && !LugarDaAmizade.TryGetValue(Tuple.Create(amigo, eu), out lugar))
                return null;

            switch (MemoriaDoCelular.Global(Amizades).GetArrayItem(lugar, TamanhoDaAmizade).Inteiro())
            {
                case AmizadeLivre:
                    return Brigados(contato, dono) ? null : ChaveDeSairJuntos;
                case EncontroMarcado:
                case EncontroAcontecendo:
                    return ChaveDeCancelarEncontro;
                default:
                    return null;
            }
        }

        /// <summary>Num trecho da história, Michael e Franklin não saem juntos.</summary>
        private static bool Brigados(int contato, int dono)
        {
            bool osDois = (contato == Michael && dono == Franklin) || (contato == Franklin && dono == Michael);
            return osDois && Feita(MissaoQueSeparaMichaelEFranklin) && !Feita(MissaoQueJuntaMichaelEFranklin);
        }

        private static bool Feita(int missao) =>
            MemoriaDoCelular.Salvos(CampoDasMissoesFeitas).GetArrayItem(missao, TamanhoDaMissaoFeita).Inteiro() != 0;
    }
}

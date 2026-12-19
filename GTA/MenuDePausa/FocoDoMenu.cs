using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O que o jogo diz sobre onde o jogador está no menu de pausa.</summary>
    internal struct FocoDoMenu
    {
        /// <summary>A tela de onde o foco veio.</summary>
        public int Anterior;

        /// <summary>A tela de agora, ou -1 quando o jogador acabou de entrar numa lista.</summary>
        public int Tela;

        /// <summary>O número da linha, ou -1 quando o jogador voltou pra esta tela.</summary>
        public int Item;

        /// <summary>False na barra de abas.</summary>
        public bool NoConteudo;

        public static FocoDoMenu Ler()
        {
            using (var anterior = new OutputArgument())
            using (var tela = new OutputArgument())
            using (var item = new OutputArgument())
            {
                Function.Call(Hash.GET_MENU_LAYOUT_CHANGED_EVENT_DETAILS, anterior, tela, item);
                return new FocoDoMenu
                {
                    Anterior = anterior.GetResult<int>(),
                    Tela = tela.GetResult<int>(),
                    Item = item.GetResult<int>(),
                    NoConteudo = Function.Call<bool>(Hash.IS_NAVIGATING_MENU_CONTENT),
                };
            }
        }

        public bool IgualA(FocoDoMenu outro) => Anterior == outro.Anterior && Tela == outro.Tela
            && Item == outro.Item && NoConteudo == outro.NoConteudo;

        public override string ToString() =>
            $"anterior={Anterior} tela={Tela} item={Item} conteúdo={NoConteudo}";
    }
}

using GTA;

namespace GtaAcessivel
{
    /// <summary>As listas Repetir missão e Repetir estranhos e doidos.</summary>
    internal sealed class MissoesPraRepetir : ConteudoDoMenu
    {
        private const int Nenhuma = -1;
        private const int EsperaDaListaMs = 1000;

        private readonly TipoDeMissao _tipo;
        private int _entrouEm;
        private bool _acabouDeEntrar;

        public MissoesPraRepetir(TipoDeMissao tipo)
        {
            _tipo = tipo;
        }

        public override string AoFocar() => PorQueNaoDa();

        /// <summary>O motivo de a lista não abrir, ou null se ela abre.</summary>
        private string PorQueNaoDa()
        {
            if (!MemoriaDasMissoes.DaPraLer)
                return Texto.De("Nesta versão do jogo eu não leio o nome das missões.");
            if (Game.IsMissionActive)
                return Texto.De("Durante uma missão não dá pra repetir outra.");

            // As duas memórias são conferidas por versão cada uma: sem a do celular, quem decide é o jogo.
            if (MemoriaDoCelular.VersaoConhecidaDoJogo && MemoriaDoCelular.OQueOJogadorFaz != MemoriaDoCelular.FazendoNada)
                return Texto.De("O jogo não deixa repetir missões agora.");

            return MemoriaDasMissoes.TemPraRepetir(_tipo) ? null : Texto.De("Ainda não há nenhuma pra repetir.");
        }

        public override string AoEntrar(int agora)
        {
            // Sem lista, a memória ainda tem a missão focada da outra.
            string motivo = PorQueNaoDa();
            _entrouEm = agora;
            _acabouDeEntrar = motivo == null;
            return motivo;
        }

        /// <summary>O número que o menu dá à linha é o da missão na lista do jogo.</summary>
        public override string AoIrPraLinha(int item, int agora) => Descrever(item);

        /// <summary>Na entrada o jogo não diz a linha pelo menu, só pela memória do script da lista.</summary>
        public override string Atualizar(int agora)
        {
            if (!_acabouDeEntrar)
                return null;

            int focada = MemoriaDasMissoes.DaPraLer ? MemoriaDasMissoes.Focada(_tipo) : Nenhuma;
            if (focada != Nenhuma)
                return Descrever(focada);
            if (agora - _entrouEm < EsperaDaListaMs)
                return null;

            _acabouDeEntrar = false;
            return Texto.De("Não consegui ler qual missão está focada.");
        }

        private string Descrever(int missao)
        {
            string nome = MemoriaDasMissoes.DaPraLer ? MemoriaDasMissoes.Nome(_tipo, missao) : null;
            string texto = nome ?? Texto.De("Missão {0}, não consegui ler o nome", missao);
            if (!_acabouDeEntrar)
                return texto;

            _acabouDeEntrar = false;
            return texto + ". " + Texto.De("Cuidado: Enter começa a missão na hora.");
        }
    }
}

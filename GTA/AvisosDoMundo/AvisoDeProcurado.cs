using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala quando o nível de procurado muda: estrelas novas, a polícia perdendo
    /// você de vista, as estrelas quase sumindo e quando elas acabam. O texto é
    /// o mesmo do item "Procurado" do menu "Jogador".
    /// </summary>
    internal sealed class AvisoDeProcurado
    {
        /// <summary>Uma estrela que sobe e já desce, ou o cinza que pisca, não vira aviso.</summary>
        private const int DuracaoDaMudancaMs = 1000;

        /// <summary>
        /// Depois de o menu "Funções" mudar as estrelas, que ele mesmo fala, as
        /// leituras são só guardadas por esse tempo: cobre a espera da mudança e
        /// o cinza que aparece logo depois.
        /// </summary>
        private const int SilencioDepoisDoMenuMs = 2000;

        private readonly MudancaEstavel<string> _situacao = new MudancaEstavel<string>(DuracaoDaMudancaMs);
        private int _caladoAte;

        /// <summary>Lê mesmo com o aviso desligado, pra que ligar não fale as estrelas que você já tinha.</summary>
        public void Atualizar(int agora, bool avisar)
        {
            if (agora < _caladoAte)
            {
                Esquecer();
                return;
            }

            string situacao = MenuDoJogador.Procurado();
            if (!_situacao.Mudou(situacao, agora) || !avisar)
                return;

            Fala.Pedir(Game.Player.WantedLevel > 0
                ? Texto.De("Procurado: {0}.", situacao)
                : Texto.De("A polícia parou de procurar você."));
        }

        /// <summary>
        /// Morte, prisão e troca de personagem também zeram as estrelas: a leitura
        /// seguinte é só guardada, sem dizer que a polícia parou de procurar.
        /// </summary>
        public void Esquecer() => _situacao.Esquecer();

        /// <summary>O menu "Funções" mudou as estrelas e já falou: não repete nem diz que a polícia parou de procurar.</summary>
        public void MudouPeloMenu(int agora)
        {
            _caladoAte = agora + SilencioDepoisDoMenuMs;
            Esquecer();
        }
    }
}

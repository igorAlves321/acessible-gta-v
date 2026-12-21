using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Liga o gravador de direção quando a configuração pede: enquanto o jogador
    /// dirige, guarda uma amostra a cada pouco e escreve no arquivo a cada poucos
    /// segundos. Grava também com o piloto ligado, pra comparar os dois.
    /// </summary>
    public partial class ModPrincipal
    {
        // Quatro amostras por segundo pegam uma freada ou uma curva sem pesar no tick.
        private const int AmostraDaGravacaoMs = 250;

        // Escrever em disco é lento: junta várias amostras por vez.
        private const int EscritaDaGravacaoMs = 2000;

        private readonly Intervalo _amostraDaGravacao = new Intervalo(AmostraDaGravacaoMs);
        private readonly Intervalo _escritaDaGravacao = new Intervalo(EscritaDaGravacaoMs);
        private GravadorDeDirecao _gravadorDeDirecao;

        private void TickGravacaoDaDirecao()
        {
            if (!_config.Direcao.GravarDirecao)
                return;

            if (_gravadorDeDirecao == null)
            {
                _gravadorDeDirecao = new GravadorDeDirecao(Caminhos.ArquivoDaGravacaoDeDirecao);
                Log.Info("Gravando a direção em " + Caminhos.ArquivoDaGravacaoDeDirecao);
                Fala.Pedir(Texto.De("Gravando a direção."));
            }

            int agora = Relogio.Agora;
            Ped jogador = Game.Player.Character;
            Vehicle veiculo = jogador.CurrentVehicle;
            bool dirigindo = veiculo != null && veiculo.Exists() && veiculo.Driver == jogador;

            if (!dirigindo)
                _gravadorDeDirecao.Recomecar();
            else if (_amostraDaGravacao.Passou(agora))
                _gravadorDeDirecao.Amostrar(veiculo, agora, _pilotoLigado);

            if (_escritaDaGravacao.Passou(agora))
                _gravadorDeDirecao.Gravar();
        }
    }
}

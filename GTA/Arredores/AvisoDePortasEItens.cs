using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala, uma vez cada, as portas e os itens de pegar que aparecem perto. É
    /// informação de fundo: espera o leitor terminar o que está dizendo.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDePortasEItensMs = 500;
        private const float RaioDasPortas = 4f;
        private const float RaioDosItens = 8f;

        private readonly Intervalo _buscaDePortasEItens = new Intervalo(IntervaloDePortasEItensMs);
        private readonly CoisasAvisadas _portasAvisadas = new CoisasAvisadas(RaioDasPortas);
        private readonly CoisasAvisadas _itensAvisados = new CoisasAvisadas(RaioDosItens);

        private void TickPortasEItens()
        {
            bool desligado = !_config.Arredores.AvisarPortas && !_config.Arredores.AvisarItens;
            if (desligado || !_buscaDePortasEItens.Passou(Game.GameTime) || Fala.Ocupada)
                return;

            Vector3 aqui = Game.Player.Character.Position;
            if (_config.Arredores.AvisarPortas)
                AvisarPortaPerto(aqui);
            if (_config.Arredores.AvisarItens)
                AvisarItemPerto(aqui);
        }

        private void AvisarPortaPerto(Vector3 aqui)
        {
            Prop porta = _portasAvisadas.MaisPertoNova(
                World.GetNearbyProps(aqui, _portasAvisadas.RaioDaBusca).Where(EhPortaDoJogo), aqui);

            if (porta != null && PortaNoSistemaDoJogo(porta, out int idDaPorta))
                FalarCoisaPerto(_portasAvisadas, porta, Texto.De("Porta {0}", EstadoDaPorta(idDaPorta)));
        }

        private static bool EhPortaDoJogo(Prop objeto)
        {
            return objeto != null && objeto.Exists()
                && !NaMaoDoJogador(objeto) && PortaNoSistemaDoJogo(objeto, out _);
        }

        private void AvisarItemPerto(Vector3 aqui)
        {
            Prop item = _itensAvisados.MaisPertoNova(
                World.GetNearbyPickupObjects(aqui, _itensAvisados.RaioDaBusca)
                    .Where(objeto => objeto != null && objeto.Exists() && objeto.IsVisible), aqui);

            if (item != null)
                FalarCoisaPerto(_itensAvisados, item, DescreverItem(item));
        }

        /// <summary>O jogo diz que é um item de pegar, mas não diz qual: o tipo vem do modelo.</summary>
        private static string DescreverItem(Prop item)
        {
            string nome = ArmasNoChao.Nome(item) ?? ItensNoChao.Nome(item);
            return nome == null ? Texto.De("Item pra pegar") : Texto.De("{0} pra pegar", nome);
        }

        private static void FalarCoisaPerto(CoisasAvisadas avisadas, Prop coisa, string descricao)
        {
            Ped eu = Game.Player.Character;
            Vector3 posicao = coisa.Position;
            Geometria.LadoDoAlvo(eu, posicao, out float frente, out float direita);
            string distancia = TextoDeDistancia.Metros(Geometria.Distancia2D(eu.Position, posicao));

            Fala.Pedir(descricao + ", " + distancia + " " + Bussola.LadoRelativo(frente, direita) + ".",
                PrioridadeDaFala.Ambiente, () => avisadas.MarcarAvisada(coisa));
        }
    }
}

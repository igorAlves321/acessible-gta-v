using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala os lugares do dia a dia (casa, hospital, loja de armas...) quando o
    /// jogador a pé passa perto. Os lugares vêm dos marcadores do mapa, então a
    /// casa é a do personagem atual. É informação de fundo: espera o leitor
    /// terminar o que está dizendo.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDosLugaresUteisMs = 2000;

        /// <summary>O marcador fica no meio do prédio: com essa folga, a entrada costuma estar dentro do raio.</summary>
        private const float RaioDosLugaresUteis = 40f;

        private const float DistanciaPraEsquecerLugar = RaioDosLugaresUteis * 2f;

        private readonly Intervalo _buscaDeLugaresUteis = new Intervalo(IntervaloDosLugaresUteisMs);
        private readonly LugaresAvisados _lugaresAvisados = new LugaresAvisados(DistanciaPraEsquecerLugar);

        private void TickLugaresUteis()
        {
            if (!_config.Arredores.AvisarLugaresUteis || !_buscaDeLugaresUteis.Passou(Game.GameTime) || Fala.Ocupada)
                return;

            Vector3 aqui = Game.Player.Character.Position;
            _lugaresAvisados.EsquecerLonge(aqui);

            // Um por vez: o próximo sai na volta seguinte, com o leitor quieto.
            foreach (TipoDeLugar tipo in LugaresUteis.Tipos)
            {
                Blip lugar = LugaresUteis.MaisPerto(tipo);
                if (lugar != null && EhLugarNovoPerto(lugar, aqui))
                {
                    FalarLugarUtil(tipo, lugar);
                    return;
                }
            }
        }

        private bool EhLugarNovoPerto(Blip lugar, Vector3 aqui)
        {
            return !_lugaresAvisados.JaAvisou(lugar.Handle)
                && Geometria.Distancia2D(aqui, lugar.Position) <= RaioDosLugaresUteis;
        }

        /// <summary>"Hospital, 35 metros, à direita."</summary>
        private void FalarLugarUtil(TipoDeLugar tipo, Blip lugar)
        {
            int marcador = lugar.Handle;
            Vector3 ponto = lugar.Position;
            Fala.Pedir(tipo.Nome + ", " + TextoDePosicao.NoChaoAte(ponto) + ".",
                PrioridadeDaFala.Ambiente, () => _lugaresAvisados.Marcar(marcador, ponto));
        }
    }
}

using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Decide quando um fogo por perto merece fala: quando aparece, quando fica
    /// muito perto, quando um veículo começa a queimar, ou quando o fogo é em
    /// outro lugar. As chamas mudam de ponto o tempo todo, e isso não é novidade.
    /// </summary>
    public sealed class VigiaDeFogo
    {
        public const float MuitoPerto = 5f;

        // Maior que MuitoPerto, pra quem fica na borda não ouvir o aviso sem parar.
        private const float DeixouDeSerMuitoPerto = 8f;

        private const float OutroLugar = 12f;
        private const int IntervaloEntreFalasMs = 5000;
        private const int SemFogoAteEsquecerMs = 6000;

        private bool _falou;
        private bool _falouMuitoPerto;
        private bool _falouVeiculo;
        private Vector3 _posicaoFalada;
        private int _falouEm;
        private int _viuEm;

        /// <param name="fogo">O fogo de agora, ou null.</param>
        public bool DeveFalar(FogoAchado fogo, int agora)
        {
            if (fogo == null)
            {
                if (agora - _viuEm > SemFogoAteEsquecerMs)
                    Esquecer();
                return false;
            }

            _viuEm = agora;
            if (fogo.Distancia > DeixouDeSerMuitoPerto)
                _falouMuitoPerto = false;

            bool ficouPerigoso = (fogo.Distancia <= MuitoPerto && !_falouMuitoPerto)
                || (fogo.EhVeiculo && !_falouVeiculo);
            bool emOutroLugar = fogo.Posicao.DistanceTo(_posicaoFalada) > OutroLugar
                && agora - _falouEm >= IntervaloEntreFalasMs;
            if (_falou && !ficouPerigoso && !emOutroLugar)
                return false;

            Lembrar(fogo, agora);
            return true;
        }

        public void Esquecer()
        {
            _falou = false;
            _falouMuitoPerto = false;
            _falouVeiculo = false;
        }

        private void Lembrar(FogoAchado fogo, int agora)
        {
            _falou = true;
            _falouMuitoPerto |= fogo.Distancia <= MuitoPerto;
            _falouVeiculo |= fogo.EhVeiculo;
            _posicaoFalada = fogo.Posicao;
            _falouEm = agora;
        }
    }
}

using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Decide quando a cobertura achada merece fala: a primeira da luta na
    /// hora, e depois uma bem diferente da última falada, ou a mesma quando o
    /// jogador andou, com um tempo entre as falas. Também diz, uma vez, quando ele
    /// chegou nela.
    /// </summary>
    public sealed class VigiaDeCobertura
    {
        /// <summary>Andando, o mesmo muro parece mudar de lugar; menos que isso é o mesmo.</summary>
        private const float MudancaQueImporta = 4f; // metros

        private const int EntreFalasMs = 8000;

        // Indo pra mesma cobertura, ouvir quanto falta é o que guia.
        private const float AndouM = 3f;
        private const int EntreFalasDaMesmaMs = 4000;

        private const float ChegouM = 1.5f;

        /// <summary>Bem maior que a de chegada, pra quem para na borda não ouvir de novo a cada passo.</summary>
        private const float SaiuM = 3f;

        private bool _falou;
        private Vector3 _falada;
        private int _falouEm;
        private float _distanciaFalada;
        private bool _chegou;

        /// <param name="distancia">Do jogador até ela, em metros.</param>
        /// <param name="agora">Game.GameTime.</param>
        public bool DeveFalar(Vector3 lugar, float distancia, int agora)
        {
            bool outroLugar = Geometria.Distancia2D(lugar, _falada) > MudancaQueImporta;
            bool andou = System.Math.Abs(distancia - _distanciaFalada) >= AndouM;
            int espera = outroLugar ? EntreFalasMs : EntreFalasDaMesmaMs;
            if (distancia <= ChegouM || (_falou && ((!outroLugar && !andou) || agora - _falouEm < espera)))
                return false;

            _falou = true;
            _falada = lugar;
            _falouEm = agora;
            _distanciaFalada = distancia;
            return true;
        }

        /// <summary>True uma vez, quando o jogador chega perto o bastante pra encostar.</summary>
        public bool AcabouDeChegar(float distancia)
        {
            if (distancia > SaiuM)
                _chegou = false;
            if (_chegou || distancia > ChegouM)
                return false;

            _chegou = true;
            return true;
        }

        /// <summary>A luta acabou: a próxima cobertura achada é falada na hora.</summary>
        public void Esquecer() => _falou = _chegou = false;
    }
}

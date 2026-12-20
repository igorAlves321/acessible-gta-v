using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Decide quando a cobertura achada merece fala: a primeira da luta na
    /// hora, e depois só uma bem diferente da última falada, com um tempo
    /// entre as falas. O bipe já diz o lado a cada busca; a fala é pra
    /// distância e pra quando muda de lugar.
    /// </summary>
    public sealed class VigiaDeCobertura
    {
        /// <summary>Andando, o mesmo muro parece mudar de lugar; menos que isso é o mesmo.</summary>
        private const float MudancaQueImporta = 4f; // metros

        private const int EntreFalasMs = 8000;

        private bool _falou;
        private Vector3 _falada;
        private int _falouEm;

        /// <param name="agora">Game.GameTime.</param>
        public bool DeveFalar(Vector3 lugar, int agora)
        {
            bool outroLugar = Geometria.Distancia2D(lugar, _falada) > MudancaQueImporta;
            if (_falou && (!outroLugar || agora - _falouEm < EntreFalasMs))
                return false;

            _falou = true;
            _falada = lugar;
            _falouEm = agora;
            return true;
        }

        /// <summary>A luta acabou: a próxima cobertura achada é falada na hora.</summary>
        public void Esquecer() => _falou = false;
    }
}

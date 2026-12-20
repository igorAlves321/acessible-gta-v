namespace GtaAcessivel
{
    /// <summary>O que o guia até o item pede neste frame.</summary>
    internal enum PassoDoGuia
    {
        Nada,
        Bipe,
        Chegou,
    }

    /// <summary>
    /// Decide o ritmo do bipe que guia até um item: mais rápido conforme chega,
    /// e um "chegou" só, a 2 metros. Não toca nem fala: só diz o que fazer.
    /// </summary>
    internal sealed class GuiaAteOItem
    {
        /// <summary>Até onde, em metros, um item é guiado.</summary>
        public const float Alcance = 20f;

        /// <summary>A essa distância, em metros, já dá pra pegar: o bipe para e o item é dito.</summary>
        private const float DistanciaDeChegada = 2f;

        // Maior que a de chegada, pra quem para na borda não ouvir "aqui" de novo a cada passo.
        private const float DistanciaPraGuiarDeNovo = 4f;

        private const int RitmoNoAlcanceMs = 1200;
        private const int RitmoNaChegadaMs = 200;

        private int _alvo;
        private bool _temAlvo;
        private bool _chegou;
        private int _ultimoBipe;

        /// <param name="alvo">O handle do item guiado agora.</param>
        /// <param name="distancia">Do jogador até o item, no chão, em metros.</param>
        /// <param name="mesmaAltura">O item está na altura do jogador, e não num andar de cima ou de baixo.</param>
        public PassoDoGuia Seguir(int alvo, float distancia, bool mesmaAltura, int agora)
        {
            if (!_temAlvo || alvo != _alvo)
            {
                // Item novo: o primeiro bipe sai já, pra o jogador saber pra onde ir.
                _temAlvo = true;
                _alvo = alvo;
                _chegou = false;
                _ultimoBipe = agora - RitmoNoAlcanceMs;
            }

            if (_chegou)
            {
                if (distancia <= DistanciaPraGuiarDeNovo)
                    return PassoDoGuia.Nada;
                _chegou = false;
            }

            // Em cima ou embaixo, "aqui" enganaria: o bipe continua no ritmo mais rápido.
            if (distancia <= DistanciaDeChegada && mesmaAltura)
            {
                _chegou = true;
                return PassoDoGuia.Chegou;
            }

            if (agora - _ultimoBipe < Ritmo(distancia))
                return PassoDoGuia.Nada;

            _ultimoBipe = agora;
            return PassoDoGuia.Bipe;
        }

        /// <summary>Sem item: o próximo que aparecer começa do zero.</summary>
        public void Esquecer() => _temAlvo = false;

        /// <summary>Milissegundos entre um bipe e outro: de 1,2 s no limite do alcance a 0,2 s quase em cima.</summary>
        private static int Ritmo(float distancia)
        {
            float fracao = Numeros.Limitar01((distancia - DistanciaDeChegada) / (Alcance - DistanciaDeChegada));
            return (int)(RitmoNaChegadaMs + fracao * (RitmoNoAlcanceMs - RitmoNaChegadaMs));
        }
    }
}

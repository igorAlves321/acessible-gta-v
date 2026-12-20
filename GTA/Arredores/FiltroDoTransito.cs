using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Diz, pro aviso de trânsito, quais veículos importam: os que vêm de lado ou
    /// de trás, rápido, e que não estão freando a tempo. Quem para atrás de você
    /// no sinal desacelera antes de chegar e não é avisado.
    /// </summary>
    internal sealed class FiltroDoTransito
    {
        /// <summary>Cosseno de 45 graus: de frente até 45 graus pra cada lado é com o assistente.</summary>
        private const float FrenteDoCarro = 0.7f;

        /// <summary>O mesmo cosseno, pra trás: dentro disso o veículo vem de trás.</summary>
        private const float TraseiraDoCarro = -0.7f;

        // Rápido de verdade: uns 30 km/h de aproximação, pra fila que anda junto não contar.
        private const float AproximacaoRapida = 8f; // m/s

        // Abaixo disso, em m/s², é só tirar o pé: não conta como frear.
        private const float FreadaMinima = 1f;

        // Quem freia e para a menos que isso do seu para-choque ainda assusta: é avisado.
        private const float FolgaDaFreada = 1.5f; // metros

        /// <summary>Com você parado, quem vem de trás só é avisado quando falta isso pra bater, em segundos.</summary>
        private const float ParadoAvisaDeTrasEm = 1f;

        /// <summary>Abaixo disso, em m/s, o seu carro conta como parado.</summary>
        private const float Parado = 1f;

        /// <summary>Leitura mais velha que isso não serve pra medir a freada.</summary>
        private const int LeituraValidaMs = 1000;

        private readonly Dictionary<int, (float Velocidade, int Em)> _leituraAnterior =
            new Dictionary<int, (float Velocidade, int Em)>();

        public bool Importa(Entity meu, Vehicle outro, int agora)
        {
            float freada = Freada(outro, agora);

            Geometria.LadoDoAlvo(meu, outro.Position, out float frente, out _);
            if (frente >= FrenteDoCarro)
                return false;

            Vector3 ateMim = Geometria.SemAltura(meu.Position - outro.Position);
            Vector3 velocidade = Geometria.SemAltura(outro.Velocity - meu.Velocity);
            float aproximacao = Vector3.Dot(velocidade, Geometria.DirecaoNoChao(ateMim));
            if (aproximacao < AproximacaoRapida || freada < 0f)
                return false;

            float vao = ateMim.Length() - Comprimentos(meu, outro);
            if (freada >= FreadaMinima && aproximacao * aproximacao / (2f * freada) <= vao - FolgaDaFreada)
                return false;

            bool deTras = frente <= TraseiraDoCarro;
            return !(deTras && meu.Speed < Parado) || vao / aproximacao <= ParadoAvisaDeTrasEm;
        }

        /// <summary>Esquece quem não aparece há um tempo, pra lista não crescer.</summary>
        public void EsquecerAntigos(int agora)
        {
            List<int> antigos = _leituraAnterior.Where(par => agora - par.Value.Em > LeituraValidaMs)
                .Select(par => par.Key).ToList();
            foreach (int veiculo in antigos)
                _leituraAnterior.Remove(veiculo);
        }

        /// <summary>
        /// Quanto o veículo perdeu de velocidade por segundo desde a última olhada.
        /// Negativo na primeira olhada: sem duas leituras não dá pra saber se ele freia.
        /// </summary>
        private float Freada(Vehicle outro, int agora)
        {
            float velocidade = outro.Speed;
            bool tinha = _leituraAnterior.TryGetValue(outro.Handle, out var anterior);
            _leituraAnterior[outro.Handle] = (velocidade, agora);

            int passou = agora - anterior.Em;
            if (!tinha || passou <= 0 || passou > LeituraValidaMs)
                return -1f;

            // Acelerando também vale como zero de freada, mas é uma leitura válida.
            return System.Math.Max(0f, (anterior.Velocidade - velocidade) * 1000f / passou);
        }

        /// <summary>Do centro ao para-choque, nos dois: o que sobra é o vão entre eles.</summary>
        private static float Comprimentos(Entity meu, Vehicle outro)
        {
            float doMeu = meu is Vehicle carro ? Veiculos.Comprimento(carro) / 2f : 0f;
            return doMeu + Veiculos.Comprimento(outro) / 2f;
        }
    }
}

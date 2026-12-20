using GTA;

namespace GtaAcessivel
{
    internal enum TipoDeObstaculo
    {
        Nada,
        Pessoa,
        Veiculo,
        Parede,
        Baixo,
    }

    /// <summary>O que a varredura achou numa zona, antes de virar estado.</summary>
    internal struct CandidatoDoRadar
    {
        public TipoDeObstaculo Tipo;
        /// <summary>Null em veículo: o nome dele só é pedido ao jogo se ele ficar com a zona.</summary>
        public string Nome;
        public float Distancia;
        public float Lado;
        public Entity Entidade;
    }

    /// <summary>Estado de um dos lados que o radar olha (esquerda, frente, direita, atrás).</summary>
    internal sealed class ZonaDoRadar
    {
        /// <summary>Faixa de quem está quase encostando.</summary>
        public const int FaixaEncostando = 4;

        public TipoDeObstaculo Tipo;
        /// <summary>O nome do jogo, se é veículo; senão, o nosso em português, traduzido ao descrever.</summary>
        public string NomeDaCoisa;
        public float Distancia;
        public float DistanciaRelativa; // 0 = encostado, 1 = no limite do alcance
        public float Lado;              // -1 esquerda, 1 direita
        public float Aproximacao;       // m/s, positivo = chegando perto
        public bool VeiculoAndando;
        public bool Movendo;
        public int Faixa = -1;          // -1 nada, 0 longe ... 3 perto, 4 quase encostando
        public int ProximoBipe;
        public int BipesIguais;
        public float DistanciaAnterior = -1f;

        public bool Livre => Faixa < 0 || Tipo == TipoDeObstaculo.Nada;

        public void Limpar()
        {
            Tipo = TipoDeObstaculo.Nada;
            NomeDaCoisa = null;
            Faixa = -1;
            BipesIguais = 0;
            DistanciaAnterior = -1f;
            Aproximacao = 0f;
            VeiculoAndando = false;
            Movendo = false;
        }

        /// <summary>O que tem nesta zona, em palavras.</summary>
        public string Descrever()
        {
            if (Livre)
                return Texto.De("livre");

            string nome = NomeDaCoisa ?? "obstáculo";
            string texto = (Tipo == TipoDeObstaculo.Veiculo ? nome : Texto.De(nome)) + ", " + TextoDeDistancia.Metros(Distancia);
            if (Tipo == TipoDeObstaculo.Veiculo && !VeiculoAndando)
                return texto + ", " + Texto.De("parado");

            bool podeVirAteVoce = Tipo == TipoDeObstaculo.Veiculo || Tipo == TipoDeObstaculo.Pessoa;
            return podeVirAteVoce && Aproximacao > 1f ? texto + ", " + Texto.De("se aproximando") : texto;
        }
    }
}

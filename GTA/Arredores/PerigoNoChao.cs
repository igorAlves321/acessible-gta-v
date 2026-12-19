using GTA.Math;

namespace GtaAcessivel
{
    internal enum TipoDePerigo
    {
        /// <summary>O chão some de uma vez.</summary>
        Queda,

        /// <summary>Descida íngreme demais pra ser escada ou rampa. A altura total não é conhecida.</summary>
        Barranco,

        Agua,
    }

    /// <summary>O que a caminhada de sondas achou à frente.</summary>
    internal struct PerigoNoChao
    {
        /// <summary>Água quase no nível do chão não precisa de altura na fala.</summary>
        private const float DesnivelQueValeFalar = 1.5f;

        public TipoDePerigo Tipo;
        public Vector3 Ponto;

        /// <summary>Quantos metros abaixo do chão de agora: o fundo da queda, ou a superfície da água.</summary>
        public float Altura;

        /// <summary>A sonda confirmou que não há chão até o limite dela.</summary>
        public bool SemFundo;

        public string Descrever()
        {
            switch (Tipo)
            {
                case TipoDePerigo.Agua:
                    return Altura < DesnivelQueValeFalar
                        ? Texto.De("Água à frente.")
                        : Texto.De("Água à frente, {0} abaixo.", TextoDeDistancia.Metros(Altura));
                case TipoDePerigo.Barranco:
                    return Texto.De("Barranco à frente.");
                default:
                    return SemFundo
                        ? Texto.De("Queda de mais de {0} à frente.", TextoDeDistancia.Metros(Altura))
                        : Texto.De("Queda de {0} à frente.", TextoDeDistancia.Metros(Altura));
            }
        }
    }
}

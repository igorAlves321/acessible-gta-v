using System.Collections.Generic;
using System.Globalization;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O que o piloto sabe do jogo num instante. Quem preenche é a leitura
    /// (LeituraDoPiloto.cs); quem usa é o detector de eventos e o decisor, que não
    /// chamam o jogo. Assim os dois podem ser testados sem o jogo.
    /// </summary>
    internal sealed class RetratoDoJogo
    {
        public int Estrelas { get; set; }

        /// <summary>As estrelas piscam: a polícia perdeu o jogador de vista.</summary>
        public bool EstrelasPiscando { get; set; }

        public bool NaMissao { get; set; }

        /// <summary>O texto do objetivo da missão, ou null.</summary>
        public string Objetivo { get; set; }

        /// <summary>O objetivo escrito manda despistar a polícia.</summary>
        public bool ObjetivoMandaDespistar { get; set; }

        /// <summary>O destino do mapa (waypoint ou marcador seguido), ou null.</summary>
        public Vector3? Destino { get; set; }

        /// <summary>Quantos inimigos (marcadores vermelhos) aparecem no mapa.</summary>
        public int Inimigos { get; set; }

        /// <summary>O alvo marcado que anda (alguém a seguir, ou o carro dele), ou null.</summary>
        public AlvoNoRetrato Alvo { get; set; }

        /// <summary>A ficha da missão de agora. Nunca null: sem ficha, vale a padrão.</summary>
        public FichaDaMissao Ficha { get; set; } = FichaDaMissao.Padrao;

        /// <summary>Pro diário: "2 estrelas piscando, missão, destino a 340 m, alvo de carro a 40 m, à vista".</summary>
        public string Descrever(Vector3 aqui)
        {
            var partes = new List<string>();
            partes.Add(Estrelas == 0 ? "sem estrelas" : Estrelas + (Estrelas == 1 ? " estrela" : " estrelas")
                + (EstrelasPiscando ? " piscando" : ""));
            partes.Add(NaMissao ? "missão" + (Ficha.Script != null ? " (ficha " + Ficha.Script + ")" : "") : "fora de missão");
            partes.Add(Destino == null ? "sem destino" : "destino a " + Metros(Geometria.Distancia2D(aqui, Destino.Value)));
            if (Alvo != null)
                partes.Add("alvo " + (Alvo.APe ? "a pé" : "de carro") + " a " + Metros(Alvo.Distancia)
                    + (Alvo.Visivel ? ", à vista" : ", fora da vista"));
            if (Inimigos > 0)
                partes.Add(Inimigos + " inimigos no mapa");
            return string.Join(", ", partes);
        }

        private static string Metros(float m) => m.ToString("F0", CultureInfo.InvariantCulture) + " m";
    }

    /// <summary>O alvo do retrato: o que o piloto precisa saber pra ir atrás dele.</summary>
    internal sealed class AlvoNoRetrato
    {
        public Vector3 Posicao { get; set; }

        public float Distancia { get; set; }

        /// <summary>Em m/s.</summary>
        public float Velocidade { get; set; }

        public bool APe { get; set; }

        /// <summary>Dá pra ver o alvo sem parede no meio.</summary>
        public bool Visivel { get; set; }
    }
}

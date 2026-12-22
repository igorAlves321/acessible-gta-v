using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>O que o piloto a pé precisa saber da luta. Quem decide é o combate; o piloto só anda de acordo.</summary>
    internal sealed class CombateDoPiloto
    {
        /// <summary>Em quem ir mirando enquanto anda, ou null.</summary>
        public Func<Ped> Alvo { get; set; }

        /// <summary>O jogador aperta o gatilho, e o tiro pode sair.</summary>
        public Func<bool> Atirando { get; set; }

        /// <summary>Tem gente atacando: andar devagar é levar tiro.</summary>
        public Func<bool> EmPerigo { get; set; }

        /// <summary>Agachado pra não ser ouvido: correr estragaria.</summary>
        public Func<bool> Furtivo { get; set; }
    }
}

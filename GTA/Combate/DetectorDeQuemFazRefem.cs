using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Quem segura um dos personagens do jogador com uma arma, como o segurança com o Michael
    /// no Prólogo. O jogo não trata ele como inimigo enquanto o refém está vivo, e só põe o
    /// marcador vermelho no fim do prazo: sem isso a mira só o pegaria tarde demais.
    /// </summary>
    public static class DetectorDeQuemFazRefem
    {
        /// <summary>Quem segura alguém fica com o corpo encostado no dele.</summary>
        private const float ColadoNoRefemM = 1.2f;

        /// <param name="podeSerRefem">Se a pessoa é um dos personagens do jogador.</param>
        /// <param name="ehAmigo">Se a missão não quer a pessoa morta: um companheiro armado do lado não é ameaça.</param>
        public static List<Ped> Filtrar(ICollection<Ped> pessoas, Func<Ped, bool> podeSerRefem, Func<Ped, bool> ehAmigo)
        {
            List<Ped> refens = pessoas.Where(pessoa => pessoa.Exists() && !pessoa.IsDead && podeSerRefem(pessoa)).ToList();
            if (refens.Count == 0)
                return refens;

            return pessoas.Where(pessoa => pessoa.Exists() && !pessoa.IsDead && pessoa.IsVisible && pessoa.IsHuman
                && !pessoa.IsInVehicle()
                && refens.Any(refem => refem != pessoa && refem.Position.DistanceTo(pessoa.Position) <= ColadoNoRefemM)
                && Pessoas.ArmadaPraAtirar(pessoa) && !ehAmigo(pessoa)).ToList();
        }
    }
}

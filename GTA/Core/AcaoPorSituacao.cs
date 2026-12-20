using System;
using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Uma das coisas que uma tecla faz, e a situação em que ela vale. Uma tecla que
    /// muda com a situação é uma lista delas, em ordem: a primeira que vale decide.
    /// </summary>
    public sealed class AcaoPorSituacao
    {
        private readonly Func<bool> _vale;
        private readonly Action _fazer;

        public AcaoPorSituacao(Func<bool> vale, Action fazer)
        {
            _vale = vale;
            _fazer = fazer;
        }

        /// <summary>A última da lista: vale em qualquer situação.</summary>
        public static AcaoPorSituacao Sempre(Action fazer) => new AcaoPorSituacao(() => true, fazer);

        /// <summary>Faz a primeira da lista que vale agora.</summary>
        public static void FazerAPrimeira(IEnumerable<AcaoPorSituacao> acoes)
        {
            foreach (AcaoPorSituacao acao in acoes)
            {
                if (acao._vale())
                {
                    acao._fazer();
                    return;
                }
            }
        }
    }
}

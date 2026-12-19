using System;

namespace GtaAcessivel
{
    /// <summary>Desfaz coisas do jogo uma a uma: a que falhar vai pro log e não impede as outras.</summary>
    public static class Limpeza
    {
        /// <param name="oQue">O que está sendo apagado, pra frase do log ("um segurança").</param>
        public static void Tentar(string oQue, Action apagar)
        {
            try
            {
                apagar();
            }
            catch (Exception ex)
            {
                Log.Erro("Não deu pra apagar " + oQue + ".", ex);
            }
        }
    }
}

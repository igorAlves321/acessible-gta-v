using System;

namespace GtaAcessivel
{
    /// <summary>Opção de ligar e desligar dos menus do mod que fica gravada no gtaAcessivel.json.</summary>
    public static class OpcaoSalva
    {
        /// <param name="nome">Em português. É traduzido na hora de falar.</param>
        public static ItemDeMenu Criar(string nome, Func<bool> ler, Action<bool> mudar)
        {
            return ItemDeMenu.Opcao(nome, ler, ligado =>
            {
                mudar(ligado);
                Configuracao.Atual.Salvar();
            });
        }
    }
}

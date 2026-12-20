using System.Collections.Generic;
using System.Linq;

namespace GtaAcessivel
{
    /// <summary>
    /// Tudo o que dá pra comer, beber e fumar pelo menu. Coisa nova é uma linha na
    /// tabela; grupo novo é um valor em TipoDeConsumo e um nome em NomeDoGrupo.
    /// A lista é nossa: nomes comuns, sem marca.
    /// </summary>
    public static class Cardapio
    {
        // Vida na escala do jogo: a barra cheia vale 100, então 25 é um quarto dela.
        // Álcool e cannabis em segundos de efeito: cada estágio vale dois minutos (Consumo).
        private static readonly Consumivel[] Itens =
        {
            Consumivel.Comida("Hambúrguer", 40),
            Consumivel.Comida("Cachorro-quente", 30),
            Consumivel.Comida("Fatia de pizza", 30),
            Consumivel.Comida("Taco", 25),
            Consumivel.Comida("Batata frita", 20),
            Consumivel.Comida("Rosquinha", 15),
            Consumivel.Comida("Barra de chocolate", 10),

            Consumivel.SemAlcool("Refrigerante", 25),
            Consumivel.SemAlcool("Energético", 20),
            Consumivel.SemAlcool("Suco de laranja", 15),
            Consumivel.SemAlcool("Café", 10),
            Consumivel.SemAlcool("Água", 10),

            Consumivel.ComAlcool("Cerveja", 60),
            Consumivel.ComAlcool("Vinho", 90),
            Consumivel.ComAlcool("Champanhe", 90),
            Consumivel.ComAlcool("Uísque", 120),
            Consumivel.ComAlcool("Vodca", 120),
            Consumivel.ComAlcool("Tequila", 120),

            Consumivel.Tabaco("Cigarro"),
            Consumivel.Tabaco("Charuto"),
            Consumivel.Cannabis("Baseado", 120),
            Consumivel.Cannabis("Bong", 240),
        };

        public static IEnumerable<TipoDeConsumo> Grupos => Itens.Select(item => item.Tipo).Distinct();

        public static List<Consumivel> DoGrupo(TipoDeConsumo tipo) => Itens.Where(item => item.Tipo == tipo).ToList();

        /// <summary>Em português. É traduzido na hora de falar.</summary>
        public static string NomeDoGrupo(TipoDeConsumo tipo)
        {
            switch (tipo)
            {
                case TipoDeConsumo.Comida: return "Comida";
                case TipoDeConsumo.BebidaSemAlcool: return "Bebidas sem álcool";
                case TipoDeConsumo.BebidaAlcoolica: return "Bebidas alcoólicas";
                default: return "Fumo";
            }
        }
    }
}

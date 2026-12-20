using GTA;

namespace GtaAcessivel
{
    /// <summary>Um lugar do corpo do alvo onde a mira presa pode ficar.</summary>
    public sealed class ParteDoCorpo
    {
        public const int Cabeca = 0;
        public const int Peito = 1;

        /// <summary>
        /// De cima pra baixo, pra que trocar seja subir ou descer pelo corpo.
        /// Os índices batem com Cabeca e Peito.
        /// </summary>
        public static readonly ParteDoCorpo[] Todas =
        {
            new ParteDoCorpo("cabeça", 1f, Bone.SkelHead),
            new ParteDoCorpo("peito", 0.7f, Bone.SkelSpine3),
            new ParteDoCorpo("barriga", 0.45f, Bone.SkelSpine0),

            // O osso da canela começa no joelho: é o meio da perna, mais fácil de acertar que o pé.
            new ParteDoCorpo("pernas", 0.15f, Bone.SkelLeftCalf, Bone.SkelRightCalf),
        };

        private ParteDoCorpo(string nome, float altura, params Bone[] ossos)
        {
            Nome = nome;
            Altura = altura;
            Ossos = ossos;
        }

        /// <summary>O que é falado ao trocar. É a chave da tradução.</summary>
        public string Nome { get; }

        /// <summary>De 0 (pés) a 1 (cabeça). Dá a nota do bipe da troca.</summary>
        public float Altura { get; }

        /// <summary>Onde mirar, na ordem: das duas pernas, vale a primeira que aparecer.</summary>
        public Bone[] Ossos { get; }
    }
}

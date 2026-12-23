using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Perguntas sobre pessoas que vários recursos fazem.</summary>
    public static class Pessoas
    {
        // Valores de GET_PED_TYPE.
        private const int TipoPolicial = 6;
        private const int TipoSwat = 27;
        private const int TipoSoldado = 29;

        // Tipos de IS_PED_ARMED: 1 corpo a corpo, 2 explosivo, 4 arma de fogo.
        private const int ArmaDeFogoOuExplosivo = 2 | 4;

        // No GTA V a pessoa morre com a vida em 100, não em 0.
        private const int VidaDeQuemMorreu = 100;

        /// <summary>Lugares de seguidor num grupo do jogo; o líder fica fora da conta.</summary>
        public const int MaximoDeSeguidores = 7;

        /// <summary>O grupo do jogador, pra passar a EhCompanheiro sem perguntar ao jogo a cada pessoa.</summary>
        public static int GrupoDoJogador() => Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player);

        /// <summary>Está no grupo do jogador ou gosta dele, como o Lamar numa missão.</summary>
        public static bool EhCompanheiro(Ped pessoa, Ped eu, int grupoDoJogador)
        {
            return EstaNoGrupo(pessoa, grupoDoJogador) || GostaDe(pessoa, eu);
        }

        /// <summary>A pessoa respeita ou gosta da outra. Quem só ignora não conta.</summary>
        public static bool GostaDe(Ped pessoa, Ped outro)
        {
            // No Script Hook V .NET os nomes estão deslocados: Companion é "respeita",
            // Respect é "gosta" e Like é "ignora" (veja Relationship.cs dele).
            Relationship relacao = pessoa.GetRelationshipWithPed(outro);
            return relacao == Relationship.Companion || relacao == Relationship.Respect;
        }

        /// <summary>O grupo tem os 7 seguidores que o jogo aceita, fora o líder.</summary>
        public static bool GrupoCheio(int grupo) => SeguidoresDoGrupo(grupo) >= MaximoDeSeguidores;

        /// <summary>Quantos seguem o líder do grupo (o líder não conta).</summary>
        public static int SeguidoresDoGrupo(int grupo)
        {
            var existe = new OutputArgument();
            var seguidores = new OutputArgument();
            Function.Call(Hash.GET_GROUP_SIZE, grupo, existe, seguidores);
            return seguidores.GetResult<int>();
        }

        /// <summary>A pessoa é membro do grupo (líder ou seguidor).</summary>
        public static bool EstaNoGrupo(Ped pessoa, int grupo) =>
            Function.Call<bool>(Hash.IS_PED_GROUP_MEMBER, pessoa, grupo);

        /// <summary>Policial, SWAT ou soldado: quem vem atrás do jogador procurado.</summary>
        public static bool EhDaLei(Ped pessoa)
        {
            int tipo = Function.Call<int>(Hash.GET_PED_TYPE, pessoa);
            return tipo == TipoPolicial || tipo == TipoSwat || tipo == TipoSoldado;
        }

        /// <summary>Está com arma de fogo ou explosivo na mão. Soco, faca e taco não contam.</summary>
        public static bool ArmadaPraAtirar(Ped pessoa) => Function.Call<bool>(Hash.IS_PED_ARMED, pessoa, ArmaDeFogoOuExplosivo);

        /// <summary>Quanto de vida resta, de 0 (morto) a 1 (cheia).</summary>
        public static float FracaoDaVida(Ped pessoa)
        {
            float total = pessoa.MaxHealth - VidaDeQuemMorreu;
            return total <= 0f ? 0f : Numeros.Limitar01((pessoa.Health - VidaDeQuemMorreu) / total);
        }

        /// <summary>Quanto de vida resta ("85%"), ou "morto".</summary>
        public static string Vida(Ped pessoa)
        {
            return pessoa.IsDead
                ? Texto.De("morto")
                : Numeros.Porcentagem(pessoa.Health - VidaDeQuemMorreu, pessoa.MaxHealth - VidaDeQuemMorreu);
        }

        /// <summary>Se há um veículo entre o ponto e uma parte do corpo da pessoa. O veículo em que cada uma está não conta.</summary>
        public static bool TemVeiculoNoMeio(Ped de, Vector3 parte, Ped ate)
        {
            // De dentro de um veículo, o raio sairia batendo nele mesmo.
            RaycastResult raio = World.Raycast(de.Bones[Bone.SkelHead].Position, parte, IntersectFlags.Vehicles, Corpo.De(de));
            return raio.DidHit && raio.HitEntity != null && raio.HitEntity != Veiculos.AtualDe(ate);
        }

        /// <summary>Uma pessoa enxerga a outra, sem parede nem objeto no meio.</summary>
        public static bool TemLinhaDeVisao(Entity de, Entity ate)
        {
            const int mundoEObjetos = (int)(IntersectFlags.Map | IntersectFlags.Objects);
            return Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, de, ate, mundoEObjetos);
        }
    }
}

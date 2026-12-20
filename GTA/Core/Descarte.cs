using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Devolve ao jogo o que o mod criou, sem tirar nada de baixo do jogador:
    /// com ele dentro, o veículo só deixa de ser do mod e o jogo some com ele depois.
    /// </summary>
    public static class Descarte
    {
        /// <summary>Apaga o veículo criado pelo mod ou, com o jogador dentro, só solta.</summary>
        public static void VeiculoCriado(Vehicle veiculo)
        {
            if (veiculo == null || !veiculo.Exists())
                return;

            if (Game.Player.Character.IsInVehicle(veiculo))
                veiculo.MarkAsNoLongerNeeded();
            else
                veiculo.Delete();
        }

        /// <summary>Apaga uma pessoa criada pelo mod. O jogador nunca.</summary>
        public static void PessoaCriada(Ped pessoa)
        {
            if (pessoa != null && pessoa.Exists() && pessoa != Game.Player.Character)
                pessoa.Delete();
        }
    }
}

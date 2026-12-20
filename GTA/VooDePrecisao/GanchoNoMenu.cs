using GTA;

namespace GtaAcessivel
{
    /// <summary>Soltar a carga, baixar e recolher o gancho, e o que dizer dele na situação.</summary>
    public partial class ModPrincipal
    {
        /// <summary>O Cargobob em que o jogador está, ou null (e fala por quê).</summary>
        private static Vehicle CargobobDoJogador()
        {
            Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
            if (Cargobob.Eh(veiculo))
                return veiculo;

            Fala.Pedir(Texto.De("Você não está num helicóptero com gancho."));
            return null;
        }

        private void SoltarCarga()
        {
            Vehicle cargobob = CargobobDoJogador();
            if (cargobob == null)
                return;

            Entity carga = Cargobob.Carga(cargobob);
            if (carga == null)
            {
                Fala.Pedir(Texto.De("Nenhuma carga presa."));
                return;
            }

            float altura = carga.HeightAboveGround;
            Cargobob.Soltar(cargobob, carga);
            Fala.Pedir(Texto.De("{0} solto a {1} do chão.", Cargobob.NomeDaCarga(carga), TextoDeDistancia.Metros(altura)));
        }

        private void BaixarOuRecolherGancho()
        {
            Vehicle cargobob = CargobobDoJogador();
            if (cargobob == null)
                return;

            if (!Cargobob.TemCorda(cargobob))
            {
                Cargobob.BaixarGancho(cargobob);
                Fala.Pedir(Texto.De("Gancho baixado."));
            }
            else if (Cargobob.Carga(cargobob) != null)
            {
                Fala.Pedir(Texto.De("Solte a carga antes de recolher o gancho."));
            }
            else
            {
                Cargobob.Recolher(cargobob);
                Fala.Pedir(Texto.De("Gancho recolhido."));
            }
        }

        /// <summary>"Carga presa: Sedan, a 2 metros do chão", "gancho baixado, sem carga" ou null fora do Cargobob.</summary>
        private static string SituacaoDoGancho()
        {
            Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
            if (!Cargobob.Eh(veiculo))
                return null;
            if (!Cargobob.TemCorda(veiculo))
                return Texto.De("gancho recolhido");

            Entity carga = Cargobob.Carga(veiculo);
            if (carga != null)
                return Texto.De("carga presa: {0}, a {1} do chão",
                    Cargobob.NomeDaCarga(carga), TextoDeDistancia.Metros(carga.HeightAboveGround));

            return Cargobob.TemIma(veiculo) ? Texto.De("ímã baixado, sem carga") : Texto.De("gancho baixado, sem carga");
        }
    }
}

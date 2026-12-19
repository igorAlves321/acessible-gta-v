using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Combate pelo ouvido. Este arquivo tem só o ciclo; cada assunto tem o seu:
    /// - CombateInimigos.cs: quantos são, onde estão, os bipes e o fim do perigo.
    /// - CombateMira.cs: quem está na mira e a mira presa.
    /// - CombateTiros.cs: os sons de acerto e os avisos de munição.
    /// - MenuDoCombate.cs: o estado do combate e as opções.
    /// </summary>
    public partial class ModPrincipal
    {
        private sealed class ParteDoCombate
        {
            public string Nome;
            public Action Tick;
            public bool AvisouErro;
        }

        private ParteDoCombate[] _partesDoCombate;

        // A varredura vem antes, porque as outras partes usam o que ela achou.
        private ParteDoCombate[] PartesDoCombate => _partesDoCombate ??= new[]
        {
            new ParteDoCombate { Nome = "inimigos", Tick = TickInimigos },
            new ParteDoCombate { Nome = "mira", Tick = TickMira },
            new ParteDoCombate { Nome = "som de acerto", Tick = TickRetornoDeTiro },
            new ParteDoCombate { Nome = "munição", Tick = TickMunicao },
        };

        /// <summary>Chamado a cada tick pelo ModPrincipal, depois do radar.</summary>
        private void TickCombate()
        {
            if (!PodeUsarRadarAgora() || MenuDePausaAberto)
            {
                PausarCombate();
                return;
            }

            foreach (ParteDoCombate parte in PartesDoCombate)
                RodarParte(parte);
        }

        /// <summary>Uma parte com erro não pode calar as outras.</summary>
        private static void RodarParte(ParteDoCombate parte)
        {
            try
            {
                parte.Tick();
            }
            catch (Exception ex)
            {
                // Um erro que se repete todo frame encheria o log: só o primeiro entra.
                if (parte.AvisouErro)
                    return;

                parte.AvisouErro = true;
                Log.Erro("Erro no combate, parte: " + parte.Nome + ".", ex);
                Fala.Pedir("Erro no combate: " + parte.Nome + ". Veja o log.", PrioridadeDaFala.Critica);
            }
        }

        private void PausarCombate()
        {
            _miraPresa.Soltar();

            // Depois de morrer, o jogador renasce longe: aquele perigo não existe mais.
            if (Game.Player.IsDead)
                _vigiaDeInimigos.Esquecer();
        }
    }
}

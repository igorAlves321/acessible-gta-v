using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Combate pelo ouvido. Este arquivo tem só o ciclo; cada assunto tem o seu:
    /// - CombateInimigos.cs: quantos são, onde estão, os bipes e o fim do perigo.
    /// - CombateMira.cs: quem está na mira e a mira presa.
    /// - CombateCobertura.cs: onde se proteger do inimigo mais perto.
    /// - CombatePosicaoDeTiro.cs: sai do lugar de onde não se vê ninguém.
    /// - CombateArmaNaMao.cs e CombateRodaDeArmas.cs: a arma certa na mão, e a roda falada.
    /// - CombateTiros.cs: os sons de acerto e os avisos de munição.
    /// - CombateInclinacao.cs: o bipe da inclinação da mira.
    /// - CombateAjudas.cs: munição infinita, invencível e polícia que ignora.
    /// - MenuDoCombate.cs: o estado do combate e as opções.
    /// </summary>
    public partial class ModPrincipal
    {
        private ParteDoTick[] _partesDoCombate;

        // A varredura vem antes, porque as outras partes usam o que ela achou.
        private ParteDoTick[] PartesDoCombate => _partesDoCombate ??= new[]
        {
            new ParteDoTick("no combate: inimigos", TickInimigos),
            new ParteDoTick("no combate: arma na mão", TickArmaNaMao),
            new ParteDoTick("no combate: mira", TickMira),
            new ParteDoTick("no combate: cobertura", TickCobertura),
            new ParteDoTick("no combate: piloto se protegendo", TickProtecaoDoPiloto),
            new ParteDoTick("no combate: posição de tiro", TickPosicaoDeTiro),
            new ParteDoTick("no combate: distância do piloto", TickDistanciaDoPiloto),
            new ParteDoTick("no combate: som de acerto", TickRetornoDeTiro),
            new ParteDoTick("no combate: munição", TickMunicao),
            new ParteDoTick("no combate: roda de armas", TickRodaDeArmas),
            new ParteDoTick("no combate: inclinação da mira", TickInclinacaoDaMira),
            new ParteDoTick("nas ajudas do combate", TickAjudas),
        };

        /// <summary>Chamado a cada tick pelo ModPrincipal, depois do radar.</summary>
        private void TickCombate()
        {
            if (!PodeUsarRadarAgora() || MenuDePausaAberto)
            {
                PausarCombate();
                return;
            }

            foreach (ParteDoTick parte in PartesDoCombate)
                parte.Rodar();
        }

        private void PausarCombate()
        {
            SoltarAsMiras();
            _faixaDaMira.Esquecer();

            // Depois de morrer, o jogador renasce longe: aquele perigo não existe mais.
            if (Game.Player.IsDead)
                _vigiaDeInimigos.Esquecer();
        }
    }
}

using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Avisa quem está armado por perto, com ou sem seguranças. Fica nesta pasta
    /// porque é a vigia que um segurança faria pelo jogador.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDosArmadosMs = 1000;
        private const float RaioDosArmados = 30f;

        // Num tiroteio de rua, sem isso o aviso não para.
        private const int EntreAvisosDeArmadosMs = 4000;

        private readonly Intervalo _varreduraDeArmados = new Intervalo(IntervaloDosArmadosMs);
        private readonly VigiaDeArmados _vigiaDeArmados = new VigiaDeArmados();
        private int _avisouArmadosEm = -EntreAvisosDeArmadosMs;

        private void TickArmados()
        {
            Ped eu = Game.Player.Character;
            // Em cena, quem aparece armado é da história, não um perigo.
            if (!_config.Segurancas.AvisarArmados || MenuDePausaAberto || eu.IsDead || MomentoDoJogo.JogoNoControle)
            {
                _vigiaDeArmados.Esquecer();
                return;
            }

            int agora = Game.GameTime;
            if (!_varreduraDeArmados.Passou(agora))
                return;

            List<Ped> novos = _vigiaDeArmados.NaoAvisados(
                World.GetNearbyPeds(eu, RaioDosArmados), eu, Segurancas.EhSeguranca);
            if (novos.Count == 0 || agora - _avisouArmadosEm < EntreAvisosDeArmadosMs)
                return;

            _avisouArmadosEm = agora;
            _vigiaDeArmados.Avisou(novos);
            Fala.Pedir(DescreverArmados(novos), PrioridadeDaFala.Critica);
        }

        /// <summary>"Arma à vista: Homem, 12 metros, à direita."</summary>
        private static string DescreverArmados(List<Ped> armados)
        {
            Ped maisPerto = armados[0];
            string onde = QuemEPessoa(maisPerto) + ", " + TextoDePosicao.DoJogadorAte(maisPerto.Position);
            return armados.Count == 1
                ? Texto.De("Arma à vista: {0}.", onde)
                : Texto.De("{0} pessoas armadas por perto. Mais perto: {1}.", armados.Count, onde);
        }
    }
}

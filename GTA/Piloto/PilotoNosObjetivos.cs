using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O piloto e os objetivos da missão. Ligado uma vez, ele para ao chegar e vai sozinho
    /// pro próximo objetivo, até o jogador assumir o controle, desligar ou a missão acabar.
    /// Ligado sem destino, ele mesmo acha o marcador do objetivo.
    /// </summary>
    public partial class ModPrincipal
    {
        // Mais perto que isso já é a chegada: ligar o piloto só falaria à toa.
        private const float LongePraContinuarM = 4f;
        private const float EmCimaDoItemM = 1.2f;

        /// <summary>O jogador ligou o piloto nesta missão e não assumiu o controle depois.</summary>
        private bool _pilotoEsperaObjetivo;

        /// <summary>Sem nada marcado, segue o que o jogo mostra: em missão, o marcador do objetivo; fora dela, a próxima missão.</summary>
        private void SeguirObjetivoSePreciso()
        {
            if (EstaSeguindoAlvo)
                return;

            if (!Game.IsMissionActive)
            {
                if (!Game.IsWaypointActive)
                    SeguirDestinoDoJogo();
                return;
            }

            // O alvo do objetivo lido, depois a rota que o jogo desenha, e só então qualquer ponto de ir.
            if (SeguirODaCor(_corDoObjetivo) || SeguirDestinoDoJogo() || SeguirODaCor(CorDoObjetivo.Amarelo)
                || SeguirODaCor(CorDoObjetivo.Verde))
                return;
            SeguirODaCor(CorDoObjetivo.Azul);
        }

        private bool SeguirODaCor(CorDoObjetivo cor)
        {
            List<Blip> alvos = cor == CorDoObjetivo.Nenhuma ? new List<Blip>() : MarcadoresDaCor(cor);
            if (alvos.Count == 0)
                return false;

            SeguirMarcador(alvos[0], NomeDoMarcador(alvos[0]));
            _bipeEhDoObjetivo = true;
            return true;
        }

        /// <summary>Mandar andar agora tiraria o jogador da posição de tiro. Com outro destino marcado, é ele quem sabe.</summary>
        private bool ObjetivoEhMirar() =>
            Game.IsMissionActive && !EstaSeguindoAlvo && !Game.IsWaypointActive && !Game.Player.Character.IsInVehicle()
            && _textoDoObjetivo != null && (_objetivoSoMirar || _objetivoDeAtirar)
            && MarcadoresDaCor(CorDoObjetivo.Vermelho).Count > 0;

        /// <summary>O objetivo mudou: se o piloto levou até o anterior, leva até este também.</summary>
        private void ContinuarProObjetivo(Blip alvo)
        {
            // Segurando a posição, ele avança sozinho quando der, já pro alvo novo.
            if (_seguraPosicao || !VaiContinuarProObjetivo())
                return;

            if (_pilotoLigado)
            {
                // Primeiro a proteção: o objetivo novo vem depois dela.
                _seguirDepoisDaProtecao |= IndoPraProtecao;
                return;
            }

            // O veículo pode estar do lado e ainda faltar entrar nele, a pessoa vai andar,
            // e o item no chão só é pego em cima dele.
            float distancia = Geometria.Distancia2D(Game.Player.Character.Position, alvo.Position);
            bool pegarItem = CorDoMarcador(alvo) == CorDoObjetivo.Verde && distancia > EmCimaDoItemM;
            bool falta = alvo.Entity is Vehicle || pegarItem || PessoaPraAcompanhar() != null
                || distancia > LongePraContinuarM;
            if (falta)
                LigarPiloto();
        }

        /// <summary>Só a pé e dirigindo na rua: no ar e na água, tomar o controle sem pedir é perigoso.</summary>
        private bool VaiContinuarProObjetivo()
        {
            if (!_pilotoEsperaObjetivo || _esperandoPassageiro || !_config.Direcao.PilotoSegueObjetivos)
                return false;

            Ped eu = Game.Player.Character;
            Vehicle veiculo = Veiculos.AtualDe(eu);
            return veiculo == null || (veiculo.Driver == eu && Veiculos.EhDeRua(veiculo));
        }

        /// <summary>O objetivo agora é mirar ou atirar: andando sozinho, o personagem atrapalha.</summary>
        private void PararPilotoPraMirar()
        {
            // Na proteção também dá pra mirar, então ele termina de chegar nela.
            if (IndoPraProtecao)
            {
                _seguirDepoisDaProtecao = false;
                return;
            }

            if (_jeitoDoPiloto is PilotoAPe && !IndoPraPosicaoDeTiro)
                DesligarPiloto(new FimDoPiloto(_pilotoEsperaObjetivo && _config.Combate.MirarNoPiloto
                    ? Texto.De("O piloto parou.") + " " + QuemMiraEQuemAtira()
                    : Texto.De("O piloto parou pra você mirar.")), false);
        }

        /// <summary>A missão tem pressa: o objetivo pede (corrida, perseguição, fuga), o alvo está fugindo ou tem prazo correndo.</summary>
        private bool MissaoTemPressa() => Game.IsMissionActive && (_objetivoTemPressa || _alvoFugindo || _prazoAcabaEm >= 0);

        private bool MissaoEhCorrida() =>
            Game.IsMissionActive && _textoDoObjetivo != null && TextoCruDoJogo.MandaVencerCorrida(_textoDoObjetivo);

        /// <summary>O lugar exato conta: marcador de missão tem que ser pisado, e pode estar dentro de um prédio.</summary>
        private static bool DestinoEhExato()
        {
            if (!SeguindoMarcador())
                return false;
            return Game.IsMissionActive
                || (IconesDaHistoria.Eh(_marcadorSeguido.Sprite) && LerDestino() == _marcadorSeguido.Position);
        }
    }
}

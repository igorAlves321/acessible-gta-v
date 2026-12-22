using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Com o piloto a pé ligado, a mira é do mod e o gatilho é do jogador. Andando, o piloto
    /// corre, e só levanta a arma pro inimigo que a mira presa escolheu enquanto o jogador atira. Parado, esperando o próximo objetivo
    /// ou com ordem de atirar, o mod segura o botão de mirar.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>O perigo continua por esse tempo depois do último sinal: sem isso, ele correria e pararia a cada inimigo que some.</summary>
        private const int PerigoAindaValeMs = 5000;

        private int _perigoEm = -PerigoAindaValeMs;
        private int _vidaDeAntes;
        private int _feridoEm = -PerigoAindaValeMs;
        private Ped _alvoDoPiloto;

        private CombateDoPiloto CriarCombateDoPiloto() => new CombateDoPiloto
        {
            Alvo = AlvoDoPilotoAPe,
            Atirando = PilotoPodeAtirar,
            EmPerigo = EmPerigoAPe,
            Furtivo = () => Furtivo(Game.Player.Character),
        };

        /// <summary>O piloto levou até um objetivo e espera o próximo, a missão mandou atirar, ou ele está numa proteção.</summary>
        private bool PilotoNaEspera => !_pilotoLigado
            && (_seguirDepoisDaProtecao || _seguraPosicao || (_pilotoEsperaObjetivo && Game.IsMissionActive));

        /// <summary>A mira é do mod agora: o piloto a pé está ligado e tem em quem mirar.</summary>
        private bool PilotoCuidaDaMira()
        {
            if (!_config.Combate.MirarNoPiloto || !(_jeitoDoPiloto is PilotoAPe || PilotoNaEspera)
                || AlvoDaMiraAtual != AlvoDaMira.Pessoas || MenuDePausaAberto || MomentoDoJogo.JogoNoControle)
                return false;

            Ped eu = Game.Player.Character;
            if (eu.IsDead || eu.IsInVehicle() || Furtivo(eu))
                return false;

            // Andando à toa enquanto espera, o jogador quer correr: mirando, ele iria devagar.
            if (PilotoNaEspera && ControlesDoJogador.MexeuPraAndar())
                return false;

            return InimigosVivos().Count > 0 || (ObjetivoEhMirar() && AlvosDaMiraEmPessoas().Count > 0);
        }

        /// <summary>Parado, o botão de mirar é apertado pelo mod, e o gatilho do jogador funciona como sempre.</summary>
        private void SegurarBotaoDeMirar()
        {
            if (!PilotoNaEspera || !PilotoCuidaDaMira())
                return;

            // Na proteção, mirar é sair dela: só na hora de atirar. Escondido, ele não vê ninguém,
            // e a mira só prende depois de sair, então a câmera vai antes pro lado do inimigo.
            Ped eu = Game.Player.Character;
            List<Ped> inimigos = InimigosVivos();
            if (eu.IsInCover)
            {
                if (!BotaoApertado(Control.Attack))
                    return;
                if (_miraPresa.Alvo == null && inimigos.Count > 0)
                    CameraDaMira.Apontar(eu, Corpo.Peito(inimigos[0]));
            }
            else if (_miraPresa.Alvo == null)
                return;

            Game.SetControlValueNormalized(Control.Aim, 1f);
        }

        /// <summary>Andando, o jogo mira no corpo: com um amigo colado no alvo, é melhor não mirar.</summary>
        private Ped AlvoDoPilotoAPe()
        {
            Ped alvo = _miraPresa.Alvo;
            return alvo != null && alvo.Exists() && !alvo.IsDead && !_miraPresa.SoACabeca && PilotoCuidaDaMira() ? alvo : null;
        }

        /// <summary>
        /// Andando, o jogo não diz quem está na mira, porque quem mira é a tarefa. O alvo que
        /// morreu continua valendo até o próximo, pro jogador ouvir que acertou.
        /// </summary>
        private Ped PessoaNaMiraDoPiloto()
        {
            Ped alvo = _jeitoDoPiloto is PilotoAPe ? AlvoDoPilotoAPe() : null;
            bool morreuAgora = alvo == null && _jeitoDoPiloto is PilotoAPe
                && _alvoDoPiloto != null && _alvoDoPiloto.Exists() && _alvoDoPiloto.IsDead;
            if (!morreuAgora)
                _alvoDoPiloto = alvo;
            return _alvoDoPiloto;
        }

        private bool PilotoPodeAtirar()
        {
            if (!BotaoApertado(Control.Attack))
                return false;

            Ped amigo = _config.Combate.NaoAtirarEmAmigo ? AmigoNaFrente(_miraPresa.PontoMirado) : null;
            if (amigo == null)
                return true;

            AvisarTiroSegurado(amigo);
            return false;
        }

        /// <summary>O companheiro que o tiro pegaria antes do alvo, ou null.</summary>
        private Ped AmigoNaFrente(Vector3 ponto)
        {
            Ped eu = Game.Player.Character;
            RaycastResult raio = World.Raycast(Corpo.Peito(eu), ponto, IntersectFlags.Peds, eu);
            return raio.DidHit && raio.HitEntity is Ped pessoa && !pessoa.IsDead && EhAmigoDaMissao(pessoa) ? pessoa : null;
        }

        /// <summary>Tem inimigo por perto, ou a vida caiu agora há pouco (o atirador pode estar longe).</summary>
        private bool EmPerigoAPe()
        {
            Ped eu = Game.Player.Character;
            int vida = eu.Health + eu.Armor;
            bool ferido = vida < _vidaDeAntes;
            _vidaDeAntes = vida;

            int agora = Game.GameTime;
            if (ferido)
                _feridoEm = agora;
            if (ferido || (InimigosEmDia && InimigosVivos().Count > 0 && !Furtivo(eu)))
                _perigoEm = agora;
            return agora - _perigoEm < PerigoAindaValeMs;
        }

        /// <summary>Agachado pra não ser visto: correr ou levantar a arma estragaria.</summary>
        private static bool Furtivo(Ped eu) =>
            Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, eu);

        /// <summary>O piloto com o objetivo de mirar: não anda, mas a mira é dele. De novo, devolve.</summary>
        private void AlternarMiraDoPiloto()
        {
            _pilotoEsperaObjetivo = !_pilotoEsperaObjetivo;
            Fala.Pedir(_pilotoEsperaObjetivo
                ? QuemMiraEQuemAtira()
                : Texto.De("Mira automática desligada. Você está no controle."));
        }

        private string QuemMiraEQuemAtira()
        {
            if (_objetivoSoMirar)
                return Texto.De("Eu miro. Não atire.");

            return TentarBotao(Control.Attack, out string atirar)
                ? Texto.De("Eu miro, você atira com {0}.", atirar)
                : Texto.De("Eu miro, você atira.");
        }
    }
}

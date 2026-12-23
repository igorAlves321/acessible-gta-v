using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Com o piloto cuidando da luta, sai do lugar de onde nenhum inimigo aparece. Sem isso a
    /// mira nunca prende, e o jogador gasta a munição na parede sem saber por quê.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int SemVistaMs = 3000;

        /// <summary>O jogador solta e aperta o gatilho: entre um tiro e outro, ele continua querendo atirar.</summary>
        private const int QuerAtirarMs = 1500;

        private const int EntreMudancasDeLugarMs = 6000;

        /// <summary>O alvo pode só passar numa fresta: para quando continua à vista.</summary>
        private const int AlvoAVistaMs = 300;

        /// <summary>Com menos vida que isso, fica escondido até ela voltar um pouco.</summary>
        private const float VidaPraMudarDeLugar = 0.4f;

        private const float MesmaProtecaoM = 2.5f;
        private const int ProtecoesPraLembrar = 6;

        private readonly BuscaDePosicaoDeTiro _buscaDePosicao = new BuscaDePosicaoDeTiro();
        private readonly Persistencia _semVista = new Persistencia();
        private readonly Persistencia _alvoAVista = new Persistencia();
        private readonly List<Vector3> _protecoesSemVista = new List<Vector3>();
        private PilotoAtePosicaoDeTiro _atePosicaoDeTiro;
        private int _quisAtirarEm = -QuerAtirarMs;
        private int _podeMudarDeLugarEm;

        private bool IndoPraPosicaoDeTiro => _jeitoDoPiloto is PilotoAtePosicaoDeTiro;

        private void TickPosicaoDeTiro()
        {
            int agora = Game.GameTime;
            if (BotaoApertado(Control.Attack) || BotaoApertado(Control.Aim))
                _quisAtirarEm = agora;

            if (InimigosEmDia && InimigosVivos().Count == 0)
                _protecoesSemVista.Clear();

            if (IndoPraPosicaoDeTiro)
            {
                PararSeOAlvoApareceu(agora);
                return;
            }

            if (!PrecisaMudarDeLugar(agora))
            {
                _semVista.Zerar();
                _buscaDePosicao.Cancelar();
                return;
            }

            if (_buscaDePosicao.Ativa)
            {
                if (_buscaDePosicao.Andar())
                    MudarDeLugar(_buscaDePosicao.Lugar);
                return;
            }

            if (_semVista.Durou(true, agora, SemVistaMs))
                _buscaDePosicao.Comecar(Game.Player.Character, InimigosVivos());
        }

        private bool PrecisaMudarDeLugar(int agora)
        {
            // Largando o caminho pra se proteger, ele já volta a andar sozinho.
            if (_miraPresa.Alvo != null || !PilotoNaEspera || _seguirDepoisDaProtecao || agora < _podeMudarDeLugarEm
                || _passoDaProtecao != PassoDaProtecao.Nenhum || _objetivoEhProteger || !PilotoCuidaDaMira())
                return false;

            Ped eu = Game.Player.Character;

            // Agachado sem atirar, não ver ninguém é o normal da proteção.
            return EmLuta(InimigosVivos()) && ArmaDaMiraPresa(eu)
                && (!eu.IsInCover || agora - _quisAtirarEm < QuerAtirarMs)
                && Pessoas.FracaoDaVida(eu) >= VidaPraMudarDeLugar;
        }

        /// <param name="lugar">De onde dá pra acertar, ou null: aí avança até o inimigo aparecer.</param>
        private void MudarDeLugar(Vector3? lugar)
        {
            _semVista.Zerar();
            _alvoAVista.Zerar();
            _podeMudarDeLugarEm = Game.GameTime + EntreMudancasDeLugarMs;

            Ped eu = Game.Player.Character;
            LembrarProtecaoSemVista(eu);
            Log.Info("Luta: sem ninguém à vista, " + (lugar == null ? "avançando até o inimigo." : "indo pra um lugar de tiro."));

            _atePosicaoDeTiro = _atePosicaoDeTiro ?? new PilotoAtePosicaoDeTiro(CriarCombateDoPiloto(), MissaoTemPressa);
            LigarPilotoCom(_atePosicaoDeTiro, eu, null, lugar ?? InimigosVivos()[0].Position);
        }

        private void PararSeOAlvoApareceu(int agora)
        {
            if (!_alvoAVista.Durou(_miraPresa.Alvo != null, agora, AlvoAVistaMs))
                return;

            // "Mira presa" já disse o que importa.
            PararPilotoCalado();
            Game.Player.Character.Task.ClearAll();
        }

        private void LembrarProtecaoSemVista(Ped eu)
        {
            if (!eu.IsInCover)
                return;

            if (_protecoesSemVista.Count >= ProtecoesPraLembrar)
                _protecoesSemVista.RemoveAt(0);
            _protecoesSemVista.Add(eu.Position);
        }

        /// <summary>Dali ele não acertava ninguém: voltar seria andar em círculo. Com pouca vida, serve pra se esconder.</summary>
        private bool ProtecaoSemVista(Vector3 lugar) =>
            Pessoas.FracaoDaVida(Game.Player.Character) >= VidaPraMudarDeLugar
            && _protecoesSemVista.Exists(ruim => Geometria.Distancia2D(ruim, lugar) <= MesmaProtecaoM);
    }
}

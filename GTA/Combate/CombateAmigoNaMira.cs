using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Amigo no meio da mira, como o Michael seguro pelo segurança no Prólogo: matar ele
    /// falha a missão, e quem não vê a tela não sabe que ele está na frente. Com ele na
    /// mira o tiro não sai, e com ele colado no alvo a mira presa vai na cabeça do alvo.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Mais perto que isso do alvo, o amigo cobre o peito dele.</summary>
        private const float AmigoColadoNoAlvoM = 1.5f;

        // HUD_COLOUR_RED: o jogo desenha como inimigo, então matar é o que ele quer.
        private const int VermelhoNaTela = 6;

        // No meio do tiroteio o amigo passa na frente toda hora: só vale avisar quando ele fica.
        private const int EntreAvisosDeTiroTravadoMs = 8000;
        private const int TiroTravadoHaMs = 1000;
        private const int FolgaDoTiroTravadoMs = 300;

        private const int IntervaloDaTravaDoJogoMs = 500;

        // A câmera leva alguns frames pra chegar no alvo; passando disso, a cena não deixa o mod virar ela.
        private const int CameraNaoObedeceMs = 1000;
        private const int EntreLadosDaMiraMs = 1500;
        private const float PertoDoCentroGraus = 1.5f;

        private const int MiraSemPrenderMs = 1500;
        private const int EntreAnotacoesDaMiraMs = 5000;

        private int _avisouTiroTravadoEm = -EntreAvisosDeTiroTravadoMs;
        private int _tiroTravadoDesde;
        private int _tiroTravadoEm = -FolgaDoTiroTravadoMs;
        private readonly Intervalo _checagemDaTravaDoJogo = new Intervalo(IntervaloDaTravaDoJogoMs);

        /// <summary>O personagem que está sem poder mirar em amigo, ou null.</summary>
        private Ped _semMirarEmAmigo;
        private readonly Persistencia _cameraTeimosa = new Persistencia();
        private readonly Intervalo _ladoDaMira = new Intervalo(EntreLadosDaMiraMs);
        private readonly Persistencia _miraSemPrender = new Persistencia();
        private readonly Intervalo _anotacaoDaMira = new Intervalo(EntreAnotacoesDaMiraMs);

        /// <summary>Segura o gatilho enquanto um amigo está na mira. Chame todo frame.</summary>
        private void NaoAtirarEmAmigo(Ped naMira)
        {
            if (!_config.Combate.NaoAtirarEmAmigo || naMira == null || naMira.IsDead
                || Game.Player.Character.IsInVehicle() || !EhAmigoDaMissao(naMira))
                return;

            bool querAtirar = BotaoApertado(Control.Attack);
            Game.DisableControlThisFrame(Control.Attack);
            Game.DisableControlThisFrame(Control.Attack2);

            if (querAtirar)
                AvisarTiroSegurado(naMira);
        }

        private void AvisarTiroSegurado(Ped amigo)
        {
            int agora = Game.GameTime;
            if (agora - _tiroTravadoEm > FolgaDoTiroTravadoMs)
                _tiroTravadoDesde = agora;
            _tiroTravadoEm = agora;
            if (agora - _tiroTravadoDesde < TiroTravadoHaMs || agora - _avisouTiroTravadoEm < EntreAvisosDeTiroTravadoMs)
                return;

            _avisouTiroTravadoEm = agora;
            Log.Info("Mira: tiro segurado, amigo na mira.");
            Fala.Pedir(Texto.De("{0} está na mira. Segurei o tiro.", QuemEPessoa(amigo)));
        }

        /// <summary>
        /// No controle, LT gruda sozinho em quem estiver mais perto, e no tiroteio era o amigo.
        /// Com inimigo por perto, o jogo deixa de mirar em amigo; depois, volta ao normal.
        /// </summary>
        private void TirarAmigoDaMiraDoJogo()
        {
            if (!_checagemDaTravaDoJogo.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            bool quer = _config.Combate.NaoAtirarEmAmigo && Game.IsMissionActive && InimigosVivos().Count > 0;
            if (_semMirarEmAmigo != null && (!quer || _semMirarEmAmigo != eu))
                DevolverMiraEmAmigo();
            if (!quer || _semMirarEmAmigo != null)
                return;

            _semMirarEmAmigo = eu;
            Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, eu, false, false);
        }

        private void DevolverMiraEmAmigo()
        {
            if (_semMirarEmAmigo != null && _semMirarEmAmigo.Exists())
                Function.Call(Hash.SET_CAN_ATTACK_FRIENDLY, _semMirarEmAmigo, true, false);
            _semMirarEmAmigo = null;
        }

        /// <summary>O tiro chega no alvo sem pegar num amigo. Com o amigo colado nele, a mira vai na cabeça.</summary>
        private bool LinhaDeTiroLivre(Ped alvo) =>
            !_config.Combate.NaoAtirarEmAmigo || !Game.IsMissionActive
            || AmigoNaFrente(Corpo.Peito(alvo)) == null || TemAmigoColado(alvo);

        /// <summary>
        /// Alguém que a missão não quer morto: um companheiro ou um dos três personagens. Quem
        /// o jogo pinta de vermelho, ou quem o objetivo manda matar pelo nome, não é.
        /// </summary>
        private bool EhAmigoDaMissao(Ped pessoa)
        {
            if (!Game.IsMissionActive)
                return false;

            Blip marcador = pessoa.AttachedBlip;
            if (marcador != null && marcador.Exists() && MarcadorDeAmigo.CorNaTela(marcador) == VermelhoNaTela)
                return false;

            string nome = NomeDePessoa.DaHistoriaOuNulo(pessoa);
            bool objetivoPedeEle = nome != null && _objetivoDeAtirar && _textoDoObjetivo != null
                && _textoDoObjetivo.IndexOf(nome, StringComparison.OrdinalIgnoreCase) >= 0;
            return !objetivoPedeEle && (EhProtagonista(pessoa) || MarcadorDeAmigo.EhAmigo(pessoa, Game.Player.Character));
        }

        private static bool EhProtagonista(Ped pessoa)
        {
            var modelo = (PedHash)pessoa.Model.Hash;
            return modelo == PedHash.Michael || modelo == PedHash.Franklin || modelo == PedHash.Trevor;
        }

        /// <summary>O alvo usa um amigo de escudo: no peito, o tiro pegaria no amigo.</summary>
        private bool TemAmigoColado(Ped alvo)
        {
            if (!TravaNaMissao || alvo.IsInVehicle())
                return false;

            foreach (Ped pessoa in World.GetNearbyPeds(alvo, AmigoColadoNoAlvoM))
            {
                if (pessoa != Game.Player.Character && !pessoa.IsDead && EhAmigoDaMissao(pessoa))
                    return true;
            }

            return false;
        }

        /// <summary>A mira prendeu mas a câmera não foi até o alvo: diz pra que lado mexer o analógico.</summary>
        private void GuiarMiraTeimosa(Ped naMira)
        {
            int agora = Game.GameTime;
            bool fora = _miraPresa.Alvo != null && naMira != _miraPresa.Alvo;
            if (!_cameraTeimosa.Durou(fora, agora, CameraNaoObedeceMs) || !_ladoDaMira.Passou(agora))
                return;

            CameraDaTela.Agora().AnguloAte(_miraPresa.PontoMirado, out float direita, out float acima);
            Log.Info($"Mira: presa, mas a câmera está a {direita:F1} graus do lado e {acima:F1} na altura.");
            if (CameraDaTela.DistanciaDoCentro(direita, acima) < PertoDoCentroGraus)
                return;

            Fala.Pedir(Math.Abs(direita) >= Math.Abs(acima)
                ? direita > 0f ? Texto.De("Mire mais pra direita.") : Texto.De("Mire mais pra esquerda.")
                : acima > 0f ? Texto.De("Mire mais pra cima.") : Texto.De("Mire mais pra baixo."));
        }

        /// <summary>O jogador mira em alguém e a mira não prende em ninguém: anota por quê, pra dar pra corrigir pelo log.</summary>
        private void AnotarMiraSemPrender(Ped naMira)
        {
            int agora = Game.GameTime;
            bool semPrender = TravaNaMissao && naMira != null && _miraPresa.Alvo == null;
            if (!_miraSemPrender.Durou(semPrender, agora, MiraSemPrenderMs) || !_anotacaoDaMira.Passou(agora))
                return;

            List<Ped> alvos = AlvosDaMiraEmPessoas();
            Log.Info($"Mira sem prender: pode={PodePrenderMira()}, mirando={Game.Player.IsAiming}, "
                + $"botão={Game.IsControlPressed(Control.Aim)}, botão desligado={BotaoApertado(Control.Aim)}, "
                + $"câmera do jogo={GameplayCamera.IsRendering}, alvos={alvos.Count}, inimigos={InimigosVivos().Count}, "
                + $"marcadores vermelhos={string.Join("/", MarcadoresDaCor(CorDoObjetivo.Vermelho).ConvertAll(m => m.Color.ToString()))}, "
                + $"arma={Game.Player.Character.Weapons.Current.Hash}.");
        }

        /// <summary>Vale também com o controle desligado neste frame pela missão ou pelo mod.</summary>
        private static bool BotaoApertado(Control controle) =>
            Game.IsControlPressed(controle)
            || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)controle);
    }
}

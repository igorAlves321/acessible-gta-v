using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Munição infinita, jogador invencível e polícia que ignora o jogador. O jogo
    /// desfaz essas coisas sozinho (morte, troca de personagem, missões), então elas
    /// são postas de novo a cada Atualizar. Ao desligar, o mod desfaz só o que ele ligou.
    /// </summary>
    internal sealed class AjudasDoJogador
    {
        private bool _municaoLigada;
        private bool _invencivelLigado;
        private bool _policiaLigada;

        // Quem recebeu a munição infinita: depois de trocar de personagem, o de antes ainda está com ela.
        private Ped _comMunicao;

        /// <summary>Põe ou tira cada ajuda conforme as opções. Chame de tempos em tempos, com o jogador vivo.</summary>
        public void Atualizar(ConfiguracaoDoCombate opcoes)
        {
            Ped eu = Game.Player.Character;
            if (!eu.Exists() || eu.IsDead)
                return;

            AtualizarMunicao(opcoes.MunicaoInfinita, eu);
            AtualizarInvencivel(opcoes.JogadorInvencivel);
            AtualizarPolicia(opcoes.PoliciaIgnora);
        }

        /// <summary>Desfaz tudo que o mod ligou. Pro fim do script.</summary>
        public void Desfazer()
        {
            AtualizarMunicao(false, Game.Player.Character);
            AtualizarInvencivel(false);
            AtualizarPolicia(false);
        }

        private void AtualizarMunicao(bool ligar, Ped eu)
        {
            if (_comMunicao != null && _comMunicao != eu && _comMunicao.Exists())
                MunicaoInfinita(_comMunicao, false);
            _comMunicao = null;

            if (ligar)
            {
                MunicaoInfinita(eu, true);
                _comMunicao = eu;
            }
            else if (_municaoLigada)
            {
                MunicaoInfinita(eu, false);
            }

            _municaoLigada = ligar;
        }

        // O pente nunca esvazia, com qualquer arma: não precisa recarregar nem gasta a reserva.
        private static void MunicaoInfinita(Ped pessoa, bool ligada) =>
            Function.Call(Hash.SET_PED_INFINITE_AMMO_CLIP, pessoa, ligada);

        private void AtualizarInvencivel(bool ligar)
        {
            if (ligar || _invencivelLigado)
                Game.Player.IsInvincible = ligar;
            _invencivelLigado = ligar;
        }

        private void AtualizarPolicia(bool ligar)
        {
            if (ligar || _policiaLigada)
                Game.Player.IgnoredByPolice = ligar;
            _policiaLigada = ligar;

            // Ignorar não tira a estrela que já veio, nem impede um crime de dar outra.
            if (ligar && Game.Player.WantedLevel > 0)
            {
                Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player, 0, false);
                Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
            }
        }
    }
}

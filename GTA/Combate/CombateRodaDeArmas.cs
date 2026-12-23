using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>A roda de armas só aparece na tela: com ela aberta, diz a arma em que o analógico está.</summary>
    public partial class ModPrincipal
    {
        /// <summary>Um toque rápido no botão troca de arma sem abrir a roda.</summary>
        private const int AbrirARodaMs = 250;

        /// <summary>Girando o analógico, só a arma em que ele para.</summary>
        private const int ParadoNaArmaMs = 120;

        private readonly Persistencia _rodaDeArmasAberta = new Persistencia();
        private readonly Persistencia _paradoNaArma = new Persistencia();
        private uint _armaDaRoda;
        private uint _armaFaladaNaRoda;

        private void TickRodaDeArmas()
        {
            // Com a roda aberta o tempo do jogo anda devagar.
            int agora = Relogio.Agora;
            Ped eu = Game.Player.Character;
            bool segurando = BotaoApertado(Control.SelectWeapon) && !eu.IsInVehicle() && !MomentoDoJogo.JogoNoControle;
            if (!_rodaDeArmasAberta.Durou(segurando, agora, AbrirARodaMs))
            {
                _armaDaRoda = _armaFaladaNaRoda = 0;
                _paradoNaArma.Zerar();
                return;
            }

            uint arma = Function.Call<uint>(Hash.HUD_GET_WEAPON_WHEEL_CURRENTLY_HIGHLIGHTED);
            if (arma != _armaDaRoda)
            {
                _armaDaRoda = arma;
                _paradoNaArma.Zerar();
            }

            if (arma == _armaFaladaNaRoda || !_paradoNaArma.Durou(true, agora, ParadoNaArmaMs))
                return;

            _armaFaladaNaRoda = arma;
            var hash = (WeaponHash)arma;
            if (!eu.Weapons.HasWeapon(hash))
            {
                Log.Info("Roda de armas: sem arma pro código " + arma + ".");
                return;
            }

            // Girar o analógico é navegar num menu: a arma nova corta a anterior.
            Fala.ResponderTecla(() => Fala.Pedir(NomeEMunicao(eu.Weapons[hash]) + "."));
        }
    }
}

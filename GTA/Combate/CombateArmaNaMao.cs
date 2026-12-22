using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Pegar uma arma do chão nem sempre põe ela na mão, e a roda de armas é só visual. Num
    /// tiroteio com a mão vazia, o mod empunha a arma que o jogador já tem, ou avisa que não tem.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaArmaMs = 500;

        /// <summary>A troca de arma é uma animação, e no meio dela a mão ainda está vazia.</summary>
        private const int MaoVaziaMs = 1000;
        private const int EntreAvisosSemArmaMs = 30000;

        private readonly Intervalo _checagemDaArma = new Intervalo(IntervaloDaArmaMs);
        private readonly Persistencia _maoVazia = new Persistencia();
        private int _avisouSemArmaEm = -EntreAvisosSemArmaMs;

        private void TickArmaNaMao()
        {
            if (!_config.Combate.EmpunharArma || !_checagemDaArma.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            if (!_maoVazia.Durou(PrecisaDeArma(eu), Game.GameTime, MaoVaziaMs))
                return;

            _maoVazia.Zerar();
            Weapon arma = ArmaDeFogoQueTem(eu);
            if (arma != null)
            {
                eu.Weapons.Select(arma.Hash, true);
                Log.Info("Arma: empunhei " + arma.Hash + ".");
                Fala.Pedir(Texto.De("Arma na mão: {0}.", Armas.Nome(arma)), PrioridadeDaFala.Importante);
                return;
            }

            if (Game.GameTime - _avisouSemArmaEm < EntreAvisosSemArmaMs)
                return;

            _avisouSemArmaEm = Game.GameTime;
            Log.Info("Arma: nenhuma de fogo com munição.");
            Fala.Pedir(Texto.De("Você está sem arma de fogo."), PrioridadeDaFala.Importante);
        }

        /// <summary>De mão vazia num tiroteio. Numa briga de soco, sacar uma arma estragaria a missão.</summary>
        private bool PrecisaDeArma(Ped eu)
        {
            if (eu.IsDead || eu.IsInVehicle() || eu.IsSwimming || Corpo.NoAr(eu) || Furtivo(eu)
                || MenuDePausaAberto || MomentoDoJogo.JogoNoControle || !Game.IsMissionActive
                || eu.Weapons.Current.Group != WeaponGroup.Unarmed)
                return false;

            List<Ped> inimigos = InimigosVivos();
            return inimigos.Count > 0 && (_objetivoDeAtirar || inimigos.Exists(Pessoas.ArmadaPraAtirar));
        }

        private static Weapon ArmaDeFogoQueTem(Ped eu)
        {
            Weapon melhor = eu.Weapons.BestWeapon;
            return melhor != null && Armas.EhDeFogo(melhor) && melhor.Ammo > 0 ? melhor : null;
        }

        /// <summary>A missão manda pegar uma arma no meio do tiroteio: encostar antes disso só atrasa.</summary>
        private bool FaltaPegarArma() =>
            _corDoObjetivo == CorDoObjetivo.Verde && ArmaDeFogoQueTem(Game.Player.Character) == null;
    }
}

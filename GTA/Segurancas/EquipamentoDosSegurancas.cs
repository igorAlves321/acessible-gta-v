using GTA;

namespace GtaAcessivel
{
    /// <summary>Traduz as opções da configuração pro que o jogo entende: modelo e armas. E o nome falado de cada opção.</summary>
    internal static class EquipamentoDosSegurancas
    {
        private const int Municao = 9999;

        // A submetralhadora é a arma que eles conseguem usar de dentro do carro.
        private const WeaponHash ArmaDoCarro = WeaponHash.MicroSMG;

        /// <summary>O mordomo usa uma variação do modelo, quando existe, pra soar e parecer diferente.</summary>
        public static PedHash Modelo(ModeloDosSegurancas modelo, bool mordomo)
        {
            switch (modelo)
            {
                case ModeloDosSegurancas.LeaoDeChacara:
                    return PedHash.Bouncer01SMM;
                case ModeloDosSegurancas.Vigilante:
                    return PedHash.Security01SMM;
                case ModeloDosSegurancas.Executivo:
                    return PedHash.Business01AMM;
                default:
                    return mordomo ? PedHash.Highsec01SMM : PedHash.Highsec02SMM;
            }
        }

        /// <summary>Tira as armas que ele tinha, dá as novas e deixa a principal na mão. Serve também pra trocar.</summary>
        public static void Armar(Ped pessoa, ArmaDosSegurancas arma)
        {
            // Sem isso, quem trocou de fuzil pra pistola continuaria escolhendo o fuzil.
            pessoa.Weapons.RemoveAll();
            WeaponHash principal = Principal(arma);
            if (principal != ArmaDoCarro)
                pessoa.Weapons.Give(ArmaDoCarro, Municao, false, true);
            pessoa.Weapons.Give(principal, Municao, true, true);
        }

        public static string Nome(ModeloDosSegurancas modelo)
        {
            switch (modelo)
            {
                case ModeloDosSegurancas.LeaoDeChacara: return Texto.De("leão de chácara");
                case ModeloDosSegurancas.Vigilante: return Texto.De("vigilante");
                case ModeloDosSegurancas.Executivo: return Texto.De("executivo");
                default: return Texto.De("de terno");
            }
        }

        public static string Nome(ArmaDosSegurancas arma)
        {
            switch (arma)
            {
                case ArmaDosSegurancas.Pistola: return Texto.De("pistola");
                case ArmaDosSegurancas.Submetralhadora: return Texto.De("submetralhadora");
                case ArmaDosSegurancas.Escopeta: return Texto.De("escopeta");
                default: return Texto.De("fuzil");
            }
        }

        public static string Nome(FormacaoDosSegurancas formacao)
        {
            switch (formacao)
            {
                case FormacaoDosSegurancas.Circulo: return Texto.De("em círculo");
                case FormacaoDosSegurancas.Linha: return Texto.De("em linha");
                default: return Texto.De("solta");
            }
        }

        private static WeaponHash Principal(ArmaDosSegurancas arma)
        {
            switch (arma)
            {
                case ArmaDosSegurancas.Pistola: return WeaponHash.CombatPistol;
                case ArmaDosSegurancas.Submetralhadora: return ArmaDoCarro;
                case ArmaDosSegurancas.Escopeta: return WeaponHash.PumpShotgun;
                default: return WeaponHash.CarbineRifle;
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Reconhece o tipo de um item de pegar que não é arma (vida, colete, dinheiro,
    /// munição, pacote) pelo modelo do objeto. O jogo não diz o tipo de um item
    /// já largado no mundo, mas cada tipo usa sempre o mesmo modelo.
    ///
    /// A lista é nossa e pequena, com os modelos dos itens mais comuns no modo
    /// história. Modelo que não existe na cópia do jogador sai no log ao montar,
    /// e item de modelo desconhecido sai no log uma vez, pra lista crescer pelo
    /// que aparece no jogo.
    /// </summary>
    internal static class ItensNoChao
    {
        private enum TipoDeItem
        {
            Vida,
            Colete,
            Dinheiro,
            Municao,
            Pacote,
        }

        /// <summary>
        /// Nome do modelo do jogo e o tipo que ele indica. Fonte: os próprios
        /// arquivos do GTA V. Cada nome é o de um modelo (.ydr) guardado nos .rpf
        /// do jogo, e dá pra conferir procurando o nome no OpenIV ou no
        /// CodeWalker, que também mostram o objeto. Na hora de montar, o log diz
        /// qual deles não existe na cópia do jogador.
        /// </summary>
        private static readonly KeyValuePair<string, TipoDeItem>[] Modelos =
        {
            Par("prop_ld_health_pack", TipoDeItem.Vida),
            Par("prop_armour_pickup", TipoDeItem.Colete),
            Par("prop_cash_pile_01", TipoDeItem.Dinheiro),
            Par("prop_cash_pile_02", TipoDeItem.Dinheiro),
            Par("prop_cash_case_01", TipoDeItem.Dinheiro),
            Par("prop_cash_case_02", TipoDeItem.Dinheiro),
            Par("prop_money_bag_01", TipoDeItem.Dinheiro),
            Par("prop_security_case_01", TipoDeItem.Dinheiro),
            Par("prop_ld_wallet_pickup", TipoDeItem.Dinheiro),
            Par("prop_ld_ammo_pack_01", TipoDeItem.Municao),
            Par("prop_ld_ammo_pack_02", TipoDeItem.Municao),
            Par("prop_ld_ammo_pack_03", TipoDeItem.Municao),
            Par("prop_drug_package", TipoDeItem.Pacote),
            Par("prop_drug_package_02", TipoDeItem.Pacote),
        };

        private static Dictionary<int, TipoDeItem> _tipoPorModelo;
        private static readonly HashSet<int> _desconhecidosAnotados = new HashSet<int>();

        /// <summary>Os itens de pegar que dá pra ver no raio, em metros. Arma largada também conta.</summary>
        public static IEnumerable<Prop> Perto(Vector3 aqui, float raio)
        {
            return World.GetNearbyPickupObjects(aqui, raio)
                .Where(objeto => objeto != null && objeto.Exists() && objeto.IsVisible);
        }

        /// <summary>O item de pegar mais perto no raio, em metros, ou null.</summary>
        public static Prop MaisPerto(Vector3 aqui, float raio)
        {
            return Perto(aqui, raio).OrderBy(item => item.Position.DistanceTo(aqui)).FirstOrDefault();
        }

        /// <summary>"Vida", "Colete", "Dinheiro"... já traduzido, ou null se o modelo não está na lista.</summary>
        public static string Nome(Prop objeto)
        {
            int modelo = objeto.Model.Hash;
            if (TipoPorModelo.TryGetValue(modelo, out TipoDeItem tipo))
                return NomeDo(tipo);

            if (_desconhecidosAnotados.Add(modelo))
                Log.Info("Item de pegar com modelo sem tipo conhecido: 0x" + modelo.ToString("X8") + ".");
            return null;
        }

        /// <summary>A pessoa ganha algo pegando: vida e colete só se faltam. Pacote e modelo desconhecido podem ser da missão.</summary>
        public static bool Falta(Prop objeto, Ped pessoa)
        {
            if (!TipoPorModelo.TryGetValue(objeto.Model.Hash, out TipoDeItem tipo))
                return false;

            switch (tipo)
            {
                case TipoDeItem.Vida: return pessoa.Health < pessoa.MaxHealth;
                case TipoDeItem.Colete: return pessoa.Armor < Game.Player.MaxArmor;
                case TipoDeItem.Dinheiro:
                case TipoDeItem.Municao: return true;
                default: return false;
            }
        }

        private static string NomeDo(TipoDeItem tipo)
        {
            switch (tipo)
            {
                case TipoDeItem.Vida: return Texto.De("Vida");
                case TipoDeItem.Colete: return Texto.De("Colete");
                case TipoDeItem.Dinheiro: return Texto.De("Dinheiro");
                case TipoDeItem.Municao: return Texto.De("Munição");
                default: return Texto.De("Pacote");
            }
        }

        // Montado na primeira vez: perguntar ao jogo se o modelo existe não cabe em todo aviso.
        private static Dictionary<int, TipoDeItem> TipoPorModelo => _tipoPorModelo ??= Montar();

        private static Dictionary<int, TipoDeItem> Montar()
        {
            var tabela = new Dictionary<int, TipoDeItem>();
            foreach (KeyValuePair<string, TipoDeItem> par in Modelos)
            {
                var modelo = new Model(par.Key);
                if (!modelo.IsInCdImage)
                    Log.Info("Modelo de item de pegar não existe nesta versão do jogo: " + par.Key + ".");

                // Entra mesmo assim: se não existe, só nunca vai bater.
                tabela[modelo.Hash] = par.Value;
            }

            return tabela;
        }

        private static KeyValuePair<string, TipoDeItem> Par(string modelo, TipoDeItem tipo)
        {
            return new KeyValuePair<string, TipoDeItem>(modelo, tipo);
        }
    }
}

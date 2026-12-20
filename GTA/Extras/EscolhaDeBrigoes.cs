using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Decide quem pode entrar no tumulto: gente da rua, a pé, e, se o jogador
    /// escolher, gangue e polícia. Ficam de fora pessoas de missão ou de outro
    /// script, o grupo do jogador, quem já tem algo com ele, e a gente comum que
    /// carrega arma de fogo, que traria bala perdida. Gangue e polícia andam
    /// armadas: quem escolhe elas sabe disso, e os tiros são avisados.
    /// </summary>
    public static class EscolhaDeBrigoes
    {
        private const float RaioDeBusca = 50f;

        /// <summary>Briga colada no jogador acertaria soco nele.</summary>
        private const float DistanciaMinimaDoJogador = 6f;

        private const float DistanciaMaximaDaDupla = 20f;
        private const float DesnivelMaximoDaDupla = 3f;

        // Valores de GET_PED_TYPE.
        private const int TipoHomemComum = 4;
        private const int TipoMulherComum = 5;
        private const int TipoPrimeiraGangue = 7;
        private const int TipoUltimaGangue = 18;

        /// <summary>Quem pode brigar, do mais perto do jogador pro mais longe.</summary>
        public static List<Ped> Disponiveis(Ped jogador, QuemBriga quem)
        {
            var pessoas = new List<Ped>();
            foreach (Ped pessoa in World.GetNearbyPeds(jogador, RaioDeBusca))
            {
                if (PodeBrigar(pessoa, jogador) && EntraNaEscolha(pessoa, quem))
                    pessoas.Add(pessoa);
            }

            Vector3 origem = jogador.Position;
            pessoas.Sort((a, b) =>
                origem.DistanceToSquared(a.Position).CompareTo(origem.DistanceToSquared(b.Position)));
            return pessoas;
        }

        /// <summary>Tira da lista a primeira pessoa que tem um par perto, e o par dela.</summary>
        public static bool TirarDupla(List<Ped> disponiveis, out Ped um, out Ped outro)
        {
            for (int i = 0; i < disponiveis.Count; i++)
            {
                um = disponiveis[i];
                outro = ParMaisPerto(disponiveis, i);
                if (outro == null)
                    continue;

                disponiveis.Remove(um);
                disponiveis.Remove(outro);
                return true;
            }

            um = null;
            outro = null;
            return false;
        }

        private static Ped ParMaisPerto(List<Ped> pessoas, int indice)
        {
            Vector3 aqui = pessoas[indice].Position;
            Ped melhor = null;
            float menor = DistanciaMaximaDaDupla;

            // Polícia não briga com polícia.
            bool daLei = Pessoas.EhDaLei(pessoas[indice]);

            // Quem vem antes na lista já foi tentado e não achou par.
            for (int i = indice + 1; i < pessoas.Count; i++)
            {
                Vector3 la = pessoas[i].Position;
                float distancia = aqui.DistanceTo(la);
                if (distancia >= menor || Math.Abs(aqui.Z - la.Z) > DesnivelMaximoDaDupla)
                    continue;
                if (daLei && Pessoas.EhDaLei(pessoas[i]))
                    continue;

                menor = distancia;
                melhor = pessoas[i];
            }

            return melhor;
        }

        private static bool PodeBrigar(Ped pessoa, Ped jogador)
        {
            return pessoa.Exists()
                && !pessoa.IsDead
                && !pessoa.IsInjured
                && pessoa.IsVisible
                && pessoa.IsHuman
                && !pessoa.IsPersistent
                && !pessoa.IsInGroup
                && !pessoa.IsInVehicle()
                && !Corpo.EmInterior(pessoa)
                && pessoa.Position.DistanceTo(jogador.Position) >= DistanciaMinimaDoJogador
                && !TemAlgoComOJogador(pessoa, jogador);
        }

        private static bool EntraNaEscolha(Ped pessoa, QuemBriga quem)
        {
            int tipo = Function.Call<int>(Hash.GET_PED_TYPE, pessoa);
            if (tipo == TipoHomemComum || tipo == TipoMulherComum)
                return !Armas.EhDeFogo(pessoa.Weapons.BestWeapon);
            if (tipo >= TipoPrimeiraGangue && tipo <= TipoUltimaGangue)
                return OpcoesDoTumulto.AceitaGangues(quem);
            return Pessoas.EhDaLei(pessoa) && OpcoesDoTumulto.AceitaPolicia(quem);
        }

        private static bool TemAlgoComOJogador(Ped pessoa, Ped jogador)
        {
            if (pessoa.IsInCombatAgainst(jogador))
                return true;

            // No SHVDN 3.6 os nomes estão deslocados: Companion é "respeita" e Respect é "gosta".
            Relationship relacao = pessoa.GetRelationshipWithPed(jogador);
            return relacao == Relationship.Companion || relacao == Relationship.Respect || relacao == Relationship.Hate;
        }
    }
}

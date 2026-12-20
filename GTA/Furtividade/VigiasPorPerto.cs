using System.Collections.Generic;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Uma pessoa que pode estragar a furtividade, e como ela olha pro jogador agora.</summary>
    internal struct Vigia
    {
        public Ped Pessoa;
        public OlharDoVigia Olhar;
        public float Distancia;
    }

    /// <summary>
    /// Quem, por perto, importa numa missão furtiva: inimigo, polícia, armado ou
    /// alguém que o jogo marcou no mapa. Pedestre comum fica de fora: ele vê o
    /// jogador o tempo todo e isso não muda nada.
    /// </summary>
    internal static class VigiasPorPerto
    {
        public const float RaioM = 60f;

        /// <summary>A vista de cada um custa caro: os mais perto bastam.</summary>
        private const int MaximoDeVigias = 10;

        // Valores de GET_RELATIONSHIP_BETWEEN_PEDS (NativeDB): 4 não gosta, 5 odeia.
        private const int NaoGosta = 4;
        private const int Odeia = 5;

        public static List<Vigia> Ler(Ped eu)
        {
            int grupo = Pessoas.GrupoDoJogador();
            var vigias = new List<Vigia>();
            foreach (Ped pessoa in World.GetNearbyPeds(eu, RaioM))
            {
                if (!Importa(pessoa, eu, grupo))
                    continue;

                float distancia = eu.Position.DistanceTo(pessoa.Position);
                vigias.Add(new Vigia { Pessoa = pessoa, Distancia = distancia });
            }

            vigias.Sort((a, b) => a.Distancia.CompareTo(b.Distancia));
            if (vigias.Count > MaximoDeVigias)
                vigias.RemoveRange(MaximoDeVigias, vigias.Count - MaximoDeVigias);

            for (int i = 0; i < vigias.Count; i++)
            {
                Vigia vigia = vigias[i];
                vigia.Olhar = LeituraDoOlhar.De(vigia.Pessoa, eu, vigia.Distancia);
                vigias[i] = vigia;
            }

            return vigias;
        }

        private static bool Importa(Ped pessoa, Ped eu, int grupo)
        {
            if (!pessoa.Exists() || pessoa.IsDead || pessoa == eu || !pessoa.IsHuman
                || Pessoas.EhCompanheiro(pessoa, eu, grupo))
                return false;

            int relacao = Function.Call<int>(Hash.GET_RELATIONSHIP_BETWEEN_PEDS, pessoa, eu);
            return relacao == NaoGosta || relacao == Odeia
                || pessoa.AttachedBlip != null
                || Pessoas.EhDaLei(pessoa)
                || Pessoas.ArmadaPraAtirar(pessoa);
        }
    }
}

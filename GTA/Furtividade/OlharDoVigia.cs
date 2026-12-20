using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>O quanto uma pessoa percebe o jogador, do mais calmo pro pior.</summary>
    internal enum OlharDoVigia
    {
        Calmo,

        /// <summary>Ouviu algo (tiro, barulho) e ficou atenta.</summary>
        Desconfia,

        /// <summary>Sabe de onde veio e está procurando.</summary>
        Procura,

        /// <summary>Tem o jogador à frente, sem parede no meio.</summary>
        Ve,

        /// <summary>Achou o jogador: alerta total ou já lutando com ele.</summary>
        Achou,
    }

    /// <summary>Lê no jogo o olhar de uma pessoa sobre o jogador.</summary>
    internal static class LeituraDoOlhar
    {
        // Valores de GET_PED_ALERTNESS (NativeDB): 0 neutro, 1 ouviu algo, 2 sabe a origem, 3 alerta total.
        private const int AlertaOuviu = 1;
        private const int AlertaSabe = 2;
        private const int AlertaTotal = 3;

        /// <summary>
        /// Mais longe que isso, mesmo de frente e sem parede, quem enxerga no jogo
        /// costuma não reparar: dizer "te vê" ali assustaria à toa.
        /// </summary>
        public const float AlcanceDaVistaM = 40f;

        public static OlharDoVigia De(Ped pessoa, Ped eu, float distancia)
        {
            int alerta = Function.Call<int>(Hash.GET_PED_ALERTNESS, pessoa);
            if (alerta >= AlertaTotal || Function.Call<bool>(Hash.IS_PED_IN_COMBAT, pessoa, eu))
                return OlharDoVigia.Achou;

            // A checagem de vista é das mais caras do jogo: só pra quem está ao alcance.
            if (distancia <= AlcanceDaVistaM && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY_IN_FRONT, pessoa, eu))
                return OlharDoVigia.Ve;

            if (alerta == AlertaSabe)
                return OlharDoVigia.Procura;
            return alerta == AlertaOuviu ? OlharDoVigia.Desconfia : OlharDoVigia.Calmo;
        }

        /// <summary>"Homem te vê" e o resto, sem gênero na frase: o mod não sabe quem é homem ou mulher na missão.</summary>
        public static string Frase(OlharDoVigia olhar, string nome)
        {
            switch (olhar)
            {
                case OlharDoVigia.Achou: return Texto.De("{0} te achou", nome);
                case OlharDoVigia.Ve: return Texto.De("{0} te vê", nome);
                case OlharDoVigia.Procura: return Texto.De("{0} procura você", nome);
                case OlharDoVigia.Desconfia: return Texto.De("{0} desconfia", nome);
                default: return nome;
            }
        }
    }
}

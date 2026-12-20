using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Recurso de localização: onde o jogador está, e data e hora do jogo.
    /// Os nomes de rua e bairro vêm do próprio jogo, no idioma em que ele está.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Rua, cruzamento (se houver), bairro e dinheiro.</summary>
        private void FalarLocalizacao()
        {
            Ped jogador = Game.Player.Character;
            string texto = DescreverLugar(jogador.Position);
            texto += ". " + MenuDoJogador.Dinheiro() + ".";
            Fala.Pedir(texto);
        }

        private void FalarDataEHora()
        {
            Fala.Pedir(HoraDoJogo() + ", " + DataDoJogo() + ".");
        }

        public static string HoraDoJogo() => World.CurrentDate.ToString("HH:mm", Idioma.Cultura);

        public static string DataDoJogo() => World.CurrentDate.ToString(Texto.De("dddd, d 'de' MMMM"), Idioma.Cultura);

        public static string DescreverLugar(Vector3 posicao)
        {
            string rua = NomeDaRua(posicao, out string cruzamento);
            string bairro = NomeDoBairro(posicao);

            string texto = string.IsNullOrEmpty(rua) ? Texto.De("Rua desconhecida") : rua;
            if (!string.IsNullOrEmpty(cruzamento))
                texto = Texto.De("{0}, esquina com {1}", texto, cruzamento);
            if (!string.IsNullOrEmpty(bairro))
                texto += ", " + bairro;

            return texto;
        }

        public static string NomeDaRua(Vector3 posicao, out string cruzamento)
        {
            var hashRua = new OutputArgument();
            var hashCruzamento = new OutputArgument();
            Function.Call(Hash.GET_STREET_NAME_AT_COORD,
                posicao.X, posicao.Y, posicao.Z, hashRua, hashCruzamento);

            uint idRua = hashRua.GetResult<uint>();
            uint idCruzamento = hashCruzamento.GetResult<uint>();

            cruzamento = idCruzamento == 0
                ? null
                : Function.Call<string>(Hash.GET_STREET_NAME_FROM_HASH_KEY, idCruzamento);

            return idRua == 0
                ? null
                : Function.Call<string>(Hash.GET_STREET_NAME_FROM_HASH_KEY, idRua);
        }

        public static string NomeDoBairro(Vector3 posicao) => NomeDaZona(CodigoDaZona(posicao));

        /// <summary>Código curto da zona do jogo naquele ponto ("DOWNT", "AIRP"), ou null.</summary>
        public static string CodigoDaZona(Vector3 posicao)
        {
            string codigo = Function.Call<string>(Hash.GET_NAME_OF_ZONE, posicao.X, posicao.Y, posicao.Z);
            return string.IsNullOrEmpty(codigo) ? null : codigo;
        }

        /// <summary>Nome da zona no idioma do jogo, que vem da tabela de textos dele. Null se o código é null.</summary>
        public static string NomeDaZona(string codigo)
        {
            if (codigo == null)
                return null;

            string nome = Game.GetLocalizedString(codigo);
            return string.IsNullOrEmpty(nome) ? codigo : nome;
        }
    }
}

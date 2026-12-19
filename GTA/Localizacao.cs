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
            texto += ". " + Game.Player.Money.ToString("N0", Idioma.PtBr) + " dólares.";
            Fala.Pedir(texto);
        }

        private void FalarDataEHora()
        {
            Fala.Pedir(HoraDoJogo() + ", " + DataDoJogo() + ".");
        }

        public static string HoraDoJogo() => World.CurrentDate.ToString("HH:mm", Idioma.PtBr);

        public static string DataDoJogo() => World.CurrentDate.ToString("dddd, d 'de' MMMM", Idioma.PtBr);

        public static string DescreverLugar(Vector3 posicao)
        {
            string rua = NomeDaRua(posicao, out string cruzamento);
            string bairro = NomeDoBairro(posicao);

            string texto = string.IsNullOrEmpty(rua) ? "Rua desconhecida" : rua;
            if (!string.IsNullOrEmpty(cruzamento))
                texto += ", esquina com " + cruzamento;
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

        public static string NomeDoBairro(Vector3 posicao)
        {
            // GET_NAME_OF_ZONE devolve um código curto (ex.: "DOWNT");
            // o nome traduzido vem da tabela de textos do jogo.
            string codigo = Function.Call<string>(Hash.GET_NAME_OF_ZONE, posicao.X, posicao.Y, posicao.Z);
            if (string.IsNullOrEmpty(codigo))
                return null;

            string nome = Game.GetLocalizedString(codigo);
            return string.IsNullOrEmpty(nome) ? codigo : nome;
        }
    }
}

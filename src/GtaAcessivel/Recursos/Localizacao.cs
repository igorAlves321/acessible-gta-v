using GTA;
using GTA.Math;
using GTA.Native;
using GtaAcessivel.Nucleo;

namespace GtaAcessivel.Recursos
{
    /// <summary>
    /// Fala onde o jogador está: nome da rua (e cruzamento, se houver) e bairro.
    /// Os nomes vêm do próprio jogo, no idioma em que ele está.
    /// </summary>
    public class Localizacao : IRecurso
    {
        public void AoTick()
        {
        }

        public bool AoAcionar(string acao)
        {
            if (acao != Acoes.FalarLocalizacao)
                return false;

            Fala.Falar(Descrever(Game.Player.Character.Position));
            return true;
        }

        public static string Descrever(Vector3 posicao)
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
            // o texto traduzido vem da tabela de textos do jogo.
            string codigo = Function.Call<string>(Hash.GET_NAME_OF_ZONE, posicao.X, posicao.Y, posicao.Z);
            if (string.IsNullOrEmpty(codigo))
                return null;

            string nome = Game.GetLocalizedString(codigo);
            return string.IsNullOrEmpty(nome) ? codigo : nome;
        }
    }
}

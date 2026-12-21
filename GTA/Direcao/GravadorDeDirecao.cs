using System;
using System.Globalization;
using System.IO;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Grava como alguém dirige, uma linha por amostra, num arquivo CSV:
    /// velocidade, pedais, volante, quanto o carro gira, tipo de rua, sentido,
    /// lado da pista e batidas. Serve pra ajustar o piloto automático ao jeito
    /// de um jogador de verdade. Não fala nada e só escreve quando pedem.
    /// </summary>
    internal sealed class GravadorDeDirecao
    {
        // Controles do jogo lidos no grupo do jogador.
        private const int GrupoDoJogador = 0;
        private const int ControleAcelerar = 71;
        private const int ControleFrear = 72;
        private const int ControleVolante = 59;
        private const int ControleFreioDeMao = 76;

        private const float MsParaKmh = 3.6f;
        private const float MeiaVolta = 180f; // graus
        private const float MsPorSegundo = 1000f;

        private const string Separador = ";";
        private const string Cabecalho = "ms;kmh;acelerador;freio;volante;freio_de_mao;giro_graus_s;"
            + "rodovia;cruzamento;sentido;lateral_m;faixas_ida;faixas_volta;bateu;piloto";

        private readonly string _arquivo;
        private readonly StringBuilder _pendente = new StringBuilder();
        private float _rumoAnterior = float.NaN;
        private int _horaAnterior;

        public GravadorDeDirecao(string arquivo)
        {
            _arquivo = arquivo;
        }

        /// <summary>Guarda uma amostra do carro agora. Só na thread do script.</summary>
        public void Amostrar(Vehicle veiculo, int agora, bool pilotoLigado)
        {
            Vector3 posicao = veiculo.Position;
            TrechoDePista trecho = LeitorDePista.TrechoMaisPerto(posicao, veiculo.ForwardVector, false);
            if (trecho != null)
                LeitorDePista.Detalhar(trecho);

            var linha = new[]
            {
                agora.ToString(CultureInfo.InvariantCulture),
                Numero(veiculo.Speed * MsParaKmh),
                Numero(Controle(ControleAcelerar)),
                Numero(Controle(ControleFrear)),
                Numero(Controle(ControleVolante)),
                Numero(Controle(ControleFreioDeMao)),
                Numero(Giro(veiculo.Heading, agora)),
                trecho == null ? "" : Sim(TemNoComo(trecho, PropriedadesDoNo.Rodovia)),
                trecho == null ? "" : Sim(TemNoComo(trecho, PropriedadesDoNo.Cruzamento)),
                trecho == null ? "" : trecho.Sentido.ToString(),
                trecho == null ? "" : Numero(trecho.Lateral(posicao)),
                trecho == null ? "" : trecho.FaixasNoSentido.ToString(CultureInfo.InvariantCulture),
                trecho == null ? "" : trecho.FaixasContrarias.ToString(CultureInfo.InvariantCulture),
                Sim(Function.Call<bool>(Hash.HAS_ENTITY_COLLIDED_WITH_ANYTHING, veiculo)),
                Sim(pilotoLigado),
            };
            _pendente.AppendLine(string.Join(Separador, linha));
        }

        /// <summary>Fora do carro o giro não tem com o que comparar: a próxima amostra começa do zero.</summary>
        public void Recomecar() => _rumoAnterior = float.NaN;

        /// <summary>Passa pro arquivo o que foi amostrado. Chame de tempos em tempos, nunca por frame.</summary>
        public void Gravar()
        {
            if (_pendente.Length == 0)
                return;

            string texto = File.Exists(_arquivo) ? _pendente.ToString() : Cabecalho + Environment.NewLine + _pendente;
            File.AppendAllText(_arquivo, texto, Encoding.UTF8);
            _pendente.Clear();
        }

        private static float Controle(int controle) =>
            Function.Call<float>(Hash.GET_CONTROL_NORMAL, GrupoDoJogador, controle);

        /// <summary>Graus por segundo; positivo é virando pra esquerda, como o rumo do jogo cresce.</summary>
        private float Giro(float rumo, int agora)
        {
            float giro = 0f;
            int passou = agora - _horaAnterior;
            if (!float.IsNaN(_rumoAnterior) && passou > 0)
            {
                float diferenca = rumo - _rumoAnterior;
                if (diferenca > MeiaVolta)
                    diferenca -= 2f * MeiaVolta;
                else if (diferenca < -MeiaVolta)
                    diferenca += 2f * MeiaVolta;
                giro = diferenca * MsPorSegundo / passou;
            }

            _rumoAnterior = rumo;
            _horaAnterior = agora;
            return giro;
        }

        private static bool TemNoComo(TrechoDePista trecho, PropriedadesDoNo propriedade) =>
            ((trecho.NoInicio | trecho.NoFim) & propriedade) != 0;

        private static string Numero(float valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);

        private static string Sim(bool valor) => valor ? "1" : "0";
    }
}

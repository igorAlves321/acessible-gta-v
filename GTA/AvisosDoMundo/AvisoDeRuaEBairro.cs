using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala a rua quando você entra numa rua nova, e o bairro quando entra num
    /// bairro novo. Os nomes vêm do jogo, os mesmos do NumPad 0.
    /// </summary>
    internal sealed class AvisoDeRuaEBairro
    {
        /// <summary>
        /// Passando por um cruzamento, a rua mais perto vira a outra por um
        /// instante. A rua nova só vale se durar isso.
        /// </summary>
        private const int DuracaoDaRuaNovaMs = 2500;

        /// <summary>A divisa de dois bairros costuma ser uma rua: andar por ela troca o bairro e volta.</summary>
        private const int DuracaoDoBairroNovoMs = 4000;

        /// <summary>Mais tarde que isso, o jogador já pode estar em outra rua: falar seria pior que calar.</summary>
        private const int ValidadeDoAvisoMs = 8000;

        private readonly MudancaEstavel<string> _rua = new MudancaEstavel<string>(DuracaoDaRuaNovaMs);
        private readonly MudancaEstavel<string> _bairro = new MudancaEstavel<string>(DuracaoDoBairroNovoMs);
        private readonly AvisoDeFundo _avisoDaRua = new AvisoDeFundo(ValidadeDoAvisoMs);
        private readonly AvisoDeFundo _avisoDoBairro = new AvisoDeFundo(ValidadeDoAvisoMs);

        /// <summary>A rua que já valeu como a de agora, ou null antes da primeira leitura.</summary>
        private string _ruaConfirmada;

        /// <summary>
        /// Lê rua e bairro mesmo com os avisos desligados, pra que ligar um
        /// deles não fale o lugar de onde você já estava.
        /// </summary>
        public void Atualizar(Ped eu, int agora, ConfiguracaoDosAvisosDoMundo opcoes)
        {
            Vector3 posicao = eu.Position;
            AtualizarRua(posicao, agora, opcoes.AvisarRuaNova && !Corpo.NoAr(eu));
            AtualizarBairro(posicao, agora, opcoes.AvisarBairroNovo);
        }

        /// <param name="avisar">Falso também voando: lá de cima as ruas passam rápido demais pra servir.</param>
        private void AtualizarRua(Vector3 posicao, int agora, bool avisar)
        {
            // Fora da rua (no mato, no mar) não há nome: a rua de antes continua valendo.
            string rua = ModPrincipal.NomeDaRua(posicao, out string cruzamento);
            if (rua != null)
            {
                string leitura = RuaQueVale(rua, cruzamento);
                if (_rua.Mudou(leitura, agora))
                {
                    _ruaConfirmada = leitura;
                    if (avisar)
                        _avisoDaRua.Trocar(leitura, agora);
                }
            }

            if (!avisar)
                _avisoDaRua.Largar();
            _avisoDaRua.Tentar(agora);
        }

        /// <summary>
        /// Parado no sinal, ou andando a pé numa esquina, o jogo pode dar a rua de
        /// lado como a principal e a sua como cruzamento. Enquanto a rua confirmada
        /// for uma das duas, ela continua valendo e não há rua nova.
        /// </summary>
        private string RuaQueVale(string rua, string cruzamento)
        {
            if (_ruaConfirmada == null)
                _ruaConfirmada = rua;
            return cruzamento == _ruaConfirmada ? _ruaConfirmada : rua;
        }

        private void AtualizarBairro(Vector3 posicao, int agora, bool avisar)
        {
            // Compara pelo código, que não muda com o idioma; fala o nome traduzido pelo jogo.
            string codigo = ModPrincipal.CodigoDaZona(posicao);
            if (codigo != null && _bairro.Mudou(codigo, agora) && avisar)
                _avisoDoBairro.Trocar(ModPrincipal.NomeDaZona(codigo), agora);

            if (!avisar)
                _avisoDoBairro.Largar();
            _avisoDoBairro.Tentar(agora);
        }
    }
}

using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Navegação curva a curva: dirigindo com o bipe do alvo ligado (NumPad
    /// ponto duas vezes, ou NumPad Mais), fala as curvas da rota do GPS do
    /// jogo: "Vire à esquerda em 120 metros" e depois "Vire à esquerda agora".
    /// Quanto mais rápido, mais cedo vêm os dois avisos. Com o carro contra a
    /// rota, fala "Dê meia-volta".
    ///
    /// A rota vem do próprio jogo (GENERATE_DIRECTIONS_TO_COORD), então vale
    /// no mapa todo sem arquivo de dados nosso.
    /// </summary>
    public partial class ModPrincipal
    {
        private const float VelocidadeMinimaDaCurva = 2f;      // m/s, uns 7 km/h

        // O aviso de longe vem uns 8 segundos antes da curva e o "agora", uns 2,5:
        // a 120 km/h, 150 metros passam em menos de 5 segundos. Devagar, valem os
        // mínimos; o máximo do aviso de longe é pra ele não falar de uma curva
        // que ainda nem dá pra imaginar. Tudo em metros de verdade (veja
        // UnidadesDoGpsPorMetro).
        private const float SegundosAteOAvisoDeCurva = 8f;
        private const float SegundosAteOAgoraDaCurva = 2.5f;
        private const float DistanciaMinimaDoAvisoDeCurvaM = 150f;
        private const float DistanciaMaximaDoAvisoDeCurvaM = 400f;
        private const float DistanciaMinimaDoAgoraDaCurvaM = 30f;
        private const float DistanciaMaximaDoAgoraDaCurvaM = 100f;

        // Passou da curva, a distância salta pra da próxima. Crescer mais que isso
        // é outra curva. Tem que ser pequeno: duas curvas pro mesmo lado a uns
        // 40 metros uma da outra saltam pouco, e um salto grande deixaria a
        // segunda calada. A leitura vem a cada 750 ms, e com o carro andando a
        // distância só diminui; só o GPS recalculando faz ela oscilar um pouco.
        private const float SaltoQueIndicaOutraCurvaM = 10f;

        // Depois do "agora" o carro está em cima da curva: qualquer aumento maior
        // que o tremor do GPS já é a próxima, por mais perto que ela venha.
        private const float SaltoDepoisDoAgoraM = 5f;

        // O aviso de longe diz a distância redonda. Perto, de 10 em 10 metros; a
        // partir de 100, de 50 em 50: lá longe a dezena muda a cada segundo, só
        // alonga a fala e não muda o que o jogador faz.
        private const float PassoCurtoDoAvisoM = 10f;
        private const float PassoLongoDoAvisoM = 50f;
        private const float InicioDoPassoLongoM = 100f;

        // O NativeDB (alloc8or) diz que a distância de GENERATE_DIRECTIONS_TO_COORD
        // "parece ser metros vezes 10". A conversão é feita num lugar só, ao ler,
        // e o log guarda o valor cru e o convertido, pra conferir no jogo.
        private const float UnidadesDoGpsPorMetro = 10f;

        // O único script do jogo que usa o native (trevor3) passa falso aqui, e o
        // NativeDB não viu diferença com verdadeiro: ficamos com o do jogo.
        private const bool TerceiroParametroDoGps = false;

        // O código 1 também aparece enquanto o GPS calcula a rota, por um instante.
        // Durando isso com o carro andando, é contramão da rota.
        private const int DuracaoContraARotaMs = 3000;

        // Ainda contra a rota depois disso, fala de novo.
        private const int RepeticaoDaMeiaVoltaMs = 15000;

        // Códigos de direção do jogo, pelo NativeDB do alloc8or: 1 é rota sendo
        // calculada ou carro contra a rota, 2 é "siga a rota", 3 e 6 viram à
        // esquerda (6 é curva fechada), 4 e 7 à direita, 5 é reto no cruzamento e
        // 8 é o GPS sem saber a rota agora. 0, 2, 5 e 8 ficam calados: reto em
        // cada cruzamento falaria sem parar. O wiki do RAGE MP numera diferente,
        // então o código cru vai pro log a cada troca, pra conferir no jogo.
        internal const int CodigoContraARota = 1;
        internal const int CodigoSigaReto = 5;
        private const int CodigoVireAEsquerda = 3;
        private const int CodigoVireADireita = 4;
        private const int CodigoVireFechadoAEsquerda = 6;
        private const int CodigoVireFechadoADireita = 7;

        // O mapa tem uns 12 km de ponta a ponta: uma curva mais longe que isso
        // não existe, é o GPS sem resposta. Negativa também.
        internal const float DistanciaMaximaDaCurvaM = 12000f;

        private readonly Intervalo _checagemDaCurva = new Intervalo(750);
        private int _codigoDaCurva;
        private int _codigoLogado = -1;
        private float _distanciaDaCurva;
        private int _avisosDaCurva;          // 0 nada falado, 1 "em X metros", 2 "agora"
        private bool _curvaACurvaFalhou;
        private readonly Persistencia _contraARota = new Persistencia();
        private int _meiaVoltaFaladaEm;
        private bool _meiaVoltaFalada;

        private void TickCurvaACurva()
        {
            // Com o piloto automático dirigindo, falar as curvas só atrapalha.
            if (!_config.NavegacaoCurvaACurva || _curvaACurvaFalhou || !EstaSeguindoAlvo || _pilotoLigado || Game.IsPaused)
            {
                EsquecerCurva();
                EsquecerMeiaVolta();
                return;
            }

            Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
            if (veiculo == null)
            {
                EsquecerCurva();
                EsquecerMeiaVolta();
                return;
            }

            // Parado, o carro não está indo contra a rota: a contagem recomeça quando ele andar.
            if (veiculo.Speed < VelocidadeMinimaDaCurva)
            {
                _contraARota.Zerar();
                return;
            }

            if (!_checagemDaCurva.Passou(Game.GameTime))
                return;

            if (!TentarObterDestino(out Vector3 destino))
                return;

            try
            {
                LerProximaDirecao(destino, out int codigo, out float distancia, out float distanciaCrua);

                LogarCodigoNovo(codigo, distancia, distanciaCrua);

                // Contra a rota, a distância pode vir sem sentido: o código basta.
                AnunciarMeiaVolta(codigo == CodigoContraARota && PodeDarMeiaVolta(veiculo));
                if (!DistanciaDaCurvaValida(distancia))
                    return;

                AnunciarCurva(codigo, distancia, veiculo.Speed);
            }
            catch (Exception ex)
            {
                _curvaACurvaFalhou = true;
                EsquecerCurva();
                EsquecerMeiaVolta();
                Log.Erro("Erro na navegação curva a curva. Ela fica desligada até recarregar a configuração.", ex);
                Fala.Pedir(Texto.De("Erro na navegação curva a curva. Ela foi desligada."), PrioridadeDaFala.Critica);
            }
        }

        /// <summary>
        /// Pergunta ao GPS do jogo qual é a próxima direção e a quantos metros ela
        /// está. A distância crua, na unidade do jogo, serve só pro log.
        /// </summary>
        internal static void LerProximaDirecao(Vector3 destino, out int codigo, out float metros, out float distanciaCrua)
        {
            destino = Terreno.ComAlturaSeFaltar(destino);

            var codigoDaDirecao = new OutputArgument();
            var naoUsado = new OutputArgument();
            var distanciaAteACurva = new OutputArgument();
            Function.Call<int>(Hash.GENERATE_DIRECTIONS_TO_COORD,
                destino.X, destino.Y, destino.Z, TerceiroParametroDoGps, codigoDaDirecao, naoUsado, distanciaAteACurva);

            codigo = codigoDaDirecao.GetResult<int>();
            distanciaCrua = distanciaAteACurva.GetResult<float>();
            metros = distanciaCrua / UnidadesDoGpsPorMetro;
        }

        /// <summary>O GPS deu uma distância de verdade (não negativa, nem maior que o mapa)?</summary>
        internal static bool DistanciaDaCurvaValida(float metros) =>
            metros >= 0f && metros <= DistanciaMaximaDaCurvaM;

        /// <summary>O código de direção do jogo é uma curva à esquerda (fechada ou não)?</summary>
        internal static bool CurvaAEsquerda(int codigo) =>
            codigo == CodigoVireAEsquerda || codigo == CodigoVireFechadoAEsquerda;

        /// <summary>O código de direção do jogo é uma curva à direita (fechada ou não)?</summary>
        internal static bool CurvaADireita(int codigo) =>
            codigo == CodigoVireADireita || codigo == CodigoVireFechadoADireita;

        /// <summary>
        /// O código e a distância crua vão pro log a cada troca, pra conferir no
        /// jogo a numeração e a conversão pra metros.
        /// </summary>
        private void LogarCodigoNovo(int codigo, float metros, float distanciaCrua)
        {
            if (codigo == _codigoLogado)
                return;

            _codigoLogado = codigo;
            Log.Info("GPS do jogo: código de direção " + codigo + ", distância crua " + distanciaCrua.ToString("0.0")
                + ", convertida " + metros.ToString("0.0") + " metros.");
        }

        /// <summary>A curva é fechada (o GPS distingue das comuns)?</summary>
        internal static bool CurvaFechada(int codigo) =>
            codigo == CodigoVireFechadoAEsquerda || codigo == CodigoVireFechadoADireita;

        /// <summary>
        /// Só veículo de rua andando pra frente: de ré, o carro já está voltando, e
        /// barco ou aeronave não seguem a rota das ruas.
        /// </summary>
        private static bool PodeDarMeiaVolta(Vehicle veiculo) =>
            Veiculos.EhDeRua(veiculo) && Vector3.Dot(veiculo.Velocity, veiculo.ForwardVector) > 0f;

        /// <summary>Contra a rota por um tempo, com o carro andando: fala, e repete se continuar.</summary>
        private void AnunciarMeiaVolta(bool contraARota)
        {
            int agora = Game.GameTime;
            if (!_contraARota.Durou(contraARota, agora, DuracaoContraARotaMs))
            {
                _meiaVoltaFalada = false;
                return;
            }

            if (_meiaVoltaFalada && agora - _meiaVoltaFaladaEm < RepeticaoDaMeiaVoltaMs)
                return;

            _meiaVoltaFalada = true;
            _meiaVoltaFaladaEm = agora;
            Fala.Pedir(Texto.De("Dê meia-volta."), PrioridadeDaFala.Critica);
        }

        /// <summary>Fala cada curva no máximo duas vezes: de longe, com a distância, e na hora de virar.</summary>
        private void AnunciarCurva(int codigo, float distancia, float velocidade)
        {
            bool praEsquerda = CurvaAEsquerda(codigo);
            if (!praEsquerda && !CurvaADireita(codigo))
            {
                EsquecerCurva();
                return;
            }

            // Outra direção, ou a distância cresceu (passou da curva e já é a próxima).
            float salto = _avisosDaCurva == 2 ? SaltoDepoisDoAgoraM : SaltoQueIndicaOutraCurvaM;
            if (codigo != _codigoDaCurva || distancia > _distanciaDaCurva + salto)
            {
                _codigoDaCurva = codigo;
                _avisosDaCurva = 0;
            }
            _distanciaDaCurva = distancia;

            bool fechada = CurvaFechada(codigo);
            if (distancia <= DistanciaDoAgora(velocidade) && _avisosDaCurva < 2)
            {
                _avisosDaCurva = 2;
                Fala.Pedir(FraseDoAgora(praEsquerda, fechada), PrioridadeDaFala.Critica);
            }
            else if (distancia <= DistanciaDoAviso(velocidade) && _avisosDaCurva < 1)
            {
                _avisosDaCurva = 1;
                Fala.Pedir(FraseDeLonge(praEsquerda, fechada, MetrosDoAviso(distancia)));
            }
        }

        private static float DistanciaDoAviso(float velocidade) => Numeros.Limitar(
            velocidade * SegundosAteOAvisoDeCurva, DistanciaMinimaDoAvisoDeCurvaM, DistanciaMaximaDoAvisoDeCurvaM);

        private static float DistanciaDoAgora(float velocidade) => Numeros.Limitar(
            velocidade * SegundosAteOAgoraDaCurva, DistanciaMinimaDoAgoraDaCurvaM, DistanciaMaximaDoAgoraDaCurvaM);

        /// <summary>A distância do aviso de longe, redonda: de 10 em 10 metros perto, de 50 em 50 longe.</summary>
        private static int MetrosDoAviso(float metros)
        {
            float passo = metros < InicioDoPassoLongoM ? PassoCurtoDoAvisoM : PassoLongoDoAvisoM;
            double redondo = Math.Round(metros / passo, MidpointRounding.AwayFromZero) * passo;
            return (int)Math.Max(passo, redondo);
        }

        private static string FraseDoAgora(bool praEsquerda, bool fechada)
        {
            if (fechada)
                return praEsquerda ? Texto.De("Curva fechada à esquerda agora.") : Texto.De("Curva fechada à direita agora.");
            return praEsquerda ? Texto.De("Vire à esquerda agora.") : Texto.De("Vire à direita agora.");
        }

        private static string FraseDeLonge(bool praEsquerda, bool fechada, int metros)
        {
            if (fechada)
                return praEsquerda
                    ? Texto.De("Curva fechada à esquerda em {0} metros.", metros)
                    : Texto.De("Curva fechada à direita em {0} metros.", metros);
            return praEsquerda
                ? Texto.De("Vire à esquerda em {0} metros.", metros)
                : Texto.De("Vire à direita em {0} metros.", metros);
        }

        private void EsquecerCurva()
        {
            _codigoDaCurva = 0;
            _distanciaDaCurva = 0f;
            _avisosDaCurva = 0;
        }

        /// <summary>Sem rota ou sem carro: a próxima contramão começa a contar do zero.</summary>
        private void EsquecerMeiaVolta()
        {
            _contraARota.Zerar();
            _meiaVoltaFalada = false;
        }

        /// <summary>Chamado ao recarregar a configuração: dá outra chance depois de um erro.</summary>
        private void ReiniciarCurvaACurva()
        {
            _curvaACurvaFalhou = false;
            EsquecerCurva();
            EsquecerMeiaVolta();
        }
    }
}

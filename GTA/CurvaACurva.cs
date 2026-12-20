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
        // mínimos, que são as distâncias de antes; o máximo do aviso de longe é
        // pra ele não falar de uma curva que ainda nem dá pra imaginar.
        private const float SegundosAteOAvisoDeCurva = 8f;
        private const float SegundosAteOAgoraDaCurva = 2.5f;
        private const float DistanciaMinimaDoAvisoDeCurva = 150f;
        private const float DistanciaMaximaDoAvisoDeCurva = 400f;
        private const float DistanciaMinimaDoAgoraDaCurva = 30f;
        private const float DistanciaMaximaDoAgoraDaCurva = 100f;

        // Passou da curva, a distância salta pra da próxima. Crescer mais que isso é outra curva.
        private const float SaltoQueIndicaOutraCurvaM = 30f;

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

        // Distância negativa ou maior que isso: o jogo não tem resposta agora.
        internal const float DistanciaMaximaDaCurva = 5000f;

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
                LerProximaDirecao(destino, out int codigo, out float distancia);

                LogarCodigoNovo(codigo, distancia);

                // Contra a rota, a distância pode vir sem sentido: o código basta.
                AnunciarMeiaVolta(codigo == CodigoContraARota && PodeDarMeiaVolta(veiculo));
                if (distancia < 0f || distancia > DistanciaMaximaDaCurva)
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

        /// <summary>Pergunta ao GPS do jogo qual é a próxima direção e a quantos metros ela está.</summary>
        internal static void LerProximaDirecao(Vector3 destino, out int codigo, out float distancia)
        {
            destino = Terreno.ComAlturaSeFaltar(destino);

            var codigoDaDirecao = new OutputArgument();
            var naoUsado = new OutputArgument();
            var distanciaAteACurva = new OutputArgument();
            Function.Call<int>(Hash.GENERATE_DIRECTIONS_TO_COORD,
                destino.X, destino.Y, destino.Z, true, codigoDaDirecao, naoUsado, distanciaAteACurva);

            codigo = codigoDaDirecao.GetResult<int>();
            distancia = distanciaAteACurva.GetResult<float>();
        }

        /// <summary>O código de direção do jogo é uma curva à esquerda (fechada ou não)?</summary>
        internal static bool CurvaAEsquerda(int codigo) =>
            codigo == CodigoVireAEsquerda || codigo == CodigoVireFechadoAEsquerda;

        /// <summary>O código de direção do jogo é uma curva à direita (fechada ou não)?</summary>
        internal static bool CurvaADireita(int codigo) =>
            codigo == CodigoVireADireita || codigo == CodigoVireFechadoADireita;

        /// <summary>O código cru vai pro log a cada troca, pra conferir a numeração no jogo.</summary>
        private void LogarCodigoNovo(int codigo, float distancia)
        {
            if (codigo == _codigoLogado)
                return;

            _codigoLogado = codigo;
            Log.Info("GPS do jogo: código de direção " + codigo + ", distância " + distancia.ToString("0.0") + ".");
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
            if (codigo != _codigoDaCurva || distancia > _distanciaDaCurva + SaltoQueIndicaOutraCurvaM)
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
                Fala.Pedir(FraseDeLonge(praEsquerda, fechada, (int)(Math.Round(distancia / 10f) * 10)));
            }
        }

        private static float DistanciaDoAviso(float velocidade) => Numeros.Limitar(
            velocidade * SegundosAteOAvisoDeCurva, DistanciaMinimaDoAvisoDeCurva, DistanciaMaximaDoAvisoDeCurva);

        private static float DistanciaDoAgora(float velocidade) => Numeros.Limitar(
            velocidade * SegundosAteOAgoraDaCurva, DistanciaMinimaDoAgoraDaCurva, DistanciaMaximaDoAgoraDaCurva);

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

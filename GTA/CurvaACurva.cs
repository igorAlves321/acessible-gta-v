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
    ///
    /// A rota vem do próprio jogo (GENERATE_DIRECTIONS_TO_COORD), então vale
    /// no mapa todo sem arquivo de dados nosso.
    /// </summary>
    public partial class ModPrincipal
    {
        private const float VelocidadeMinimaDaCurva = 2f;      // m/s, uns 7 km/h
        private const float DistanciaDoAvisoDeCurva = 150f;
        private const float DistanciaDoAgoraDaCurva = 30f;

        // Códigos de direção do jogo, pelo NativeDB do alloc8or: 2 é "siga a rota",
        // 3 e 6 viram à esquerda (6 é curva fechada), 4 e 7 à direita, 5 é reto.
        // O wiki do RAGE MP numera diferente, então o código cru vai pro log
        // a cada troca, pra conferir no jogo.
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

        private void TickCurvaACurva()
        {
            // Com o piloto automático dirigindo, falar as curvas só atrapalha.
            if (!_config.NavegacaoCurvaACurva || _curvaACurvaFalhou || !EstaSeguindoAlvo || _pilotoLigado || Game.IsPaused)
            {
                EsquecerCurva();
                return;
            }

            Vehicle veiculo = Veiculos.AtualDe(Game.Player.Character);
            if (veiculo == null)
            {
                EsquecerCurva();
                return;
            }

            if (veiculo.Speed < VelocidadeMinimaDaCurva || !_checagemDaCurva.Passou(Game.GameTime))
                return;

            if (!TentarObterDestino(out Vector3 destino))
                return;

            try
            {
                LerProximaDirecao(destino, out int codigo, out float distancia);

                if (distancia < 0f || distancia > DistanciaMaximaDaCurva)
                    return;

                AnunciarCurva(codigo, distancia);
            }
            catch (Exception ex)
            {
                _curvaACurvaFalhou = true;
                EsquecerCurva();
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

        /// <summary>Fala cada curva no máximo duas vezes: de longe, com a distância, e na hora de virar.</summary>
        private void AnunciarCurva(int codigo, float distancia)
        {
            if (codigo != _codigoLogado)
            {
                _codigoLogado = codigo;
                Log.Info("GPS do jogo: código de direção " + codigo + ", distância " + distancia.ToString("0.0") + ".");
            }

            bool praEsquerda = CurvaAEsquerda(codigo);
            if (!praEsquerda && !CurvaADireita(codigo))
            {
                EsquecerCurva();
                return;
            }

            // Outra direção, ou a distância cresceu (passou da curva e já é a próxima).
            if (codigo != _codigoDaCurva || distancia > _distanciaDaCurva + 30f)
            {
                _codigoDaCurva = codigo;
                _avisosDaCurva = 0;
            }
            _distanciaDaCurva = distancia;

            if (distancia <= DistanciaDoAgoraDaCurva && _avisosDaCurva < 2)
            {
                _avisosDaCurva = 2;
                Fala.Pedir(praEsquerda ? Texto.De("Vire à esquerda agora.") : Texto.De("Vire à direita agora."),
                    PrioridadeDaFala.Critica);
            }
            else if (distancia <= DistanciaDoAvisoDeCurva && _avisosDaCurva < 1)
            {
                _avisosDaCurva = 1;
                int metros = (int)(Math.Round(distancia / 10f) * 10);
                Fala.Pedir(praEsquerda
                    ? Texto.De("Vire à esquerda em {0} metros.", metros)
                    : Texto.De("Vire à direita em {0} metros.", metros));
            }
        }

        private void EsquecerCurva()
        {
            _codigoDaCurva = 0;
            _distanciaDaCurva = 0f;
            _avisosDaCurva = 0;
        }

        /// <summary>Chamado ao recarregar a configuração: dá outra chance depois de um erro.</summary>
        private void ReiniciarCurvaACurva()
        {
            _curvaACurvaFalhou = false;
            EsquecerCurva();
        }
    }
}

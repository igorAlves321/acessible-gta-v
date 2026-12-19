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

        // Códigos de direção do jogo. Só esses dois viram fala: os outros são
        // seguir reto ou valores que ainda não conferimos no jogo.
        private const int CodigoVireAEsquerda = 2;
        private const int CodigoVireADireita = 3;

        private readonly Intervalo _checagemDaCurva = new Intervalo(750);
        private int _codigoDaCurva;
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

                // Distância negativa ou enorme: o jogo não tem resposta agora.
                if (distancia < 0f || distancia > 5000f)
                    return;

                AnunciarCurva(codigo, distancia);
            }
            catch (Exception ex)
            {
                _curvaACurvaFalhou = true;
                EsquecerCurva();
                Log.Erro("Erro na navegação curva a curva. Ela fica desligada até recarregar a configuração.", ex);
                Fala.Pedir("Erro na navegação curva a curva. Ela foi desligada.", PrioridadeDaFala.Critica);
            }
        }

        /// <summary>Pergunta ao GPS do jogo qual é a próxima direção e a quantos metros ela está.</summary>
        private static void LerProximaDirecao(Vector3 destino, out int codigo, out float distancia)
        {
            // O waypoint pode vir sem altura; o cálculo da rota quer uma.
            if (destino.Z == 0f)
                destino.Z = World.GetGroundHeight(new Vector2(destino.X, destino.Y));

            var codigoDaDirecao = new OutputArgument();
            var naoUsado = new OutputArgument();
            var distanciaAteACurva = new OutputArgument();
            Function.Call<int>(Hash.GENERATE_DIRECTIONS_TO_COORD,
                destino.X, destino.Y, destino.Z, true, codigoDaDirecao, naoUsado, distanciaAteACurva);

            codigo = codigoDaDirecao.GetResult<int>();
            distancia = distanciaAteACurva.GetResult<float>();
        }

        /// <summary>Fala cada curva no máximo duas vezes: de longe, com a distância, e na hora de virar.</summary>
        private void AnunciarCurva(int codigo, float distancia)
        {
            string lado = LadoDaCurva(codigo);
            if (lado == null)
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
                Fala.Pedir("Vire à " + lado + " agora.", PrioridadeDaFala.Critica);
            }
            else if (distancia <= DistanciaDoAvisoDeCurva && _avisosDaCurva < 1)
            {
                _avisosDaCurva = 1;
                int metros = (int)(Math.Round(distancia / 10f) * 10);
                Fala.Pedir("Vire à " + lado + " em " + metros + " metros.");
            }
        }

        /// <summary>"esquerda", "direita", ou null quando não é curva que o mod fala.</summary>
        private static string LadoDaCurva(int codigo)
        {
            switch (codigo)
            {
                case CodigoVireAEsquerda: return "esquerda";
                case CodigoVireADireita: return "direita";
                default: return null;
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

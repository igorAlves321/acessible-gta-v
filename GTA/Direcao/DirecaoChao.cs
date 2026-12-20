using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Água no caminho do carro: olha à frente (ou atrás, de ré) pelo chão que o
    /// ChaoNoCaminho lê, avisa com fala e tom e, nos modos Assistivo e Completo,
    /// freia antes de chegar lá. Parado na beira, não deixa acelerar pra dentro.
    /// O aviso vale em qualquer modo e velocidade; só o freio depende do modo.
    /// Barco e veículo anfíbio ficam de fora: pra eles água é caminho.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoChaoMs = 100;

        // Até onde olhar: segundos de viagem, entre um mínimo e um máximo em metros de caminho.
        private const float SegundosOlhadosNoCaminho = 3.5f;
        private const float AlcanceMinimoNoCaminho = 6f;
        private const float AlcanceMaximoNoCaminho = 90f;

        /// <summary>Uma leitura solta da água não vira aviso: tem que durar isso.</summary>
        private const int AguaConfirmadaMs = 300;

        /// <summary>Sem perigo por esse tempo, o próximo é falado de novo.</summary>
        private const int EsquecerPerigoDoChaoMs = 3000;

        private const int IntervaloDoTomDoChaoMs = 1500;

        // A conta da parada: freada firme (m/s²), tempo até o freio pegar (s) e folga (m).
        private const float FreadaAntesDoChao = 6f;
        private const float ReacaoAntesDoChao = 0.4f;
        private const float FolgaAntesDoChao = 3f;

        /// <summary>Abaixo disso, em m/s, o carro está parado e o mod só tira o acelerador.</summary>
        private const float VelocidadeParaFrearNoChao = 1f;

        /// <summary>Mais fechado que isso (raio de uns 6 m) é leitura errada do rumo.</summary>
        private const float CurvaMaximaGrausPorMetro = 9.5f;

        /// <summary>Mais devagar que isso, em m/s, o rumo muda pouco e a conta da curva vira ruído.</summary>
        private const float VelocidadeParaMedirCurva = 2f;

        private readonly Intervalo _leituraDoChao = new Intervalo(IntervaloDoChaoMs);
        private readonly Persistencia _aguaNoCaminho = new Persistencia();
        private PerigoNoCaminho _perigoDoChao;
        private PerigoDoChao _perigoConfirmado;
        private bool _chaoLidoDeRe;
        private PerigoDoChao _perigoAvisado;
        private bool _avisadoDeRe;
        private int _ultimoPerigoDoChao;
        private int _proximoTomDoChao;
        private bool _avisouSegurarNoChao;

        private float _rumoAnteriorDoChao;
        private int _rumoLidoEm;
        private float _curvaDoCarro;

        private void TickChaoNoCaminho()
        {
            bool ligado = _config.Direcao.AvisarAguaAFrente && !_pilotoLigado && !Game.IsPaused && !MenuDePausaAberto;
            Vehicle veiculo = ligado ? CarroQuePrecisaDeChao() : null;
            if (veiculo == null)
            {
                EsquecerChaoNoCaminho();
                return;
            }

            float velocidade = Vector3.Dot(veiculo.Velocity, veiculo.ForwardVector);
            bool deRe = IndoDeRe(velocidade);
            if (_leituraDoChao.Passou(Game.GameTime))
            {
                LerChaoNoCaminho(veiculo, velocidade, deRe);
                AvisarChaoNoCaminho(velocidade, deRe);
            }

            SegurarAntesDoChao(velocidade, deRe);
        }

        /// <summary>O carro do jogador ao volante, se água for perigo pra ele.</summary>
        private static Vehicle CarroQuePrecisaDeChao()
        {
            Vehicle veiculo = CarroQueOJogadorDirige();
            bool andaNaAgua = veiculo != null && (veiculo.IsAmphibious || veiculo.IsSubmarineCar);
            return andaNaAgua ? null : veiculo;
        }

        /// <summary>Andando pra trás ou, parado, pedindo ré (o freio parado vira ré).</summary>
        private static bool IndoDeRe(float velocidade)
        {
            if (velocidade < -VelocidadeParadoAssistente)
                return true;
            if (velocidade > VelocidadeParadoAssistente)
                return false;
            return JogadorDandoRe() && !JogadorAcelerando();
        }

        /// <summary>Lê o valor bruto: o mod pode estar desabilitando a ré.</summary>
        private static bool JogadorDandoRe() =>
            Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, (int)Control.VehicleBrake);

        private void LerChaoNoCaminho(Vehicle veiculo, float velocidade, bool deRe)
        {
            if (deRe != _chaoLidoDeRe)
                _aguaNoCaminho.Zerar(); // o perigo da frente não vale pra trás

            var (minimo, maximo) = veiculo.Model.Dimensions;
            Vector3 partida = veiculo.GetOffsetPosition(new Vector3(0f, deRe ? minimo.Y : maximo.Y, minimo.Z));
            float rumo = veiculo.Heading + (deRe ? 180f : 0f);
            float alcance = Numeros.Limitar(Math.Abs(velocidade) * SegundosOlhadosNoCaminho,
                AlcanceMinimoNoCaminho, AlcanceMaximoNoCaminho);

            // Atrás da parede ou do carro que o freio automático já vê, o chão não importa: o carro para antes.
            if (!deRe && Game.GameTime <= _resultadoValidoAte)
                alcance = Math.Min(alcance, _distanciaAoObstaculo + 1f);

            _perigoDoChao = ChaoNoCaminho.Olhar(partida, rumo, CurvaDoCarro(veiculo, velocidade), alcance);
            _chaoLidoDeRe = deRe;

            int agora = Game.GameTime;
            bool agua = _aguaNoCaminho.Durou(_perigoDoChao.Tipo == PerigoDoChao.Agua, agora, AguaConfirmadaMs);
            _perigoConfirmado = agua ? PerigoDoChao.Agua : PerigoDoChao.Nenhum;
        }

        /// <summary>
        /// Graus de rumo por metro, pela virada do carro desde a última leitura.
        /// Medido, e não tirado do ângulo da roda: moto inclina em vez de virar a roda.
        /// </summary>
        private float CurvaDoCarro(Vehicle veiculo, float velocidade)
        {
            int agora = Game.GameTime;
            float rumo = veiculo.Heading;
            float segundos = (agora - _rumoLidoEm) / 1000f;
            float virou = (rumo - _rumoAnteriorDoChao + 540f) % 360f - 180f;
            _rumoAnteriorDoChao = rumo;
            _rumoLidoEm = agora;

            float rapidez = Math.Abs(velocidade);
            if (segundos <= 0f || segundos > 3f * IntervaloDoChaoMs / 1000f || rapidez < VelocidadeParaMedirCurva)
            {
                _curvaDoCarro = 0f;
                return 0f;
            }

            // De ré o carro anda pro lado contrário, mas o caminho vira pro mesmo lado que o rumo.
            float medida = Numeros.Limitar(virou / segundos / rapidez, -CurvaMaximaGrausPorMetro, CurvaMaximaGrausPorMetro);
            _curvaDoCarro = (_curvaDoCarro + medida) / 2f; // meia a meia com a anterior: tira o tremor da leitura
            return _curvaDoCarro;
        }

        /// <summary>Fala o perigo novo uma vez. Enquanto o carro vai pra ele, repete só o tom.</summary>
        private void AvisarChaoNoCaminho(float velocidade, bool deRe)
        {
            int agora = Game.GameTime;
            if (_perigoConfirmado == PerigoDoChao.Nenhum)
            {
                if (agora - _ultimoPerigoDoChao > EsquecerPerigoDoChaoMs)
                {
                    _perigoAvisado = PerigoDoChao.Nenhum;
                    _avisouSegurarNoChao = false;
                }
                return;
            }

            _ultimoPerigoDoChao = agora;
            if (_perigoConfirmado != _perigoAvisado || deRe != _avisadoDeRe)
            {
                _perigoAvisado = _perigoConfirmado;
                _avisadoDeRe = deRe;
                Log.Info("Chão no caminho: " + _perigoConfirmado + (deRe ? " atrás" : " à frente") + ", a "
                    + _perigoDoChao.Distancia.ToString("F1") + " m, " + velocidade.ToString("F1") + " m/s.");
                Fala.Pedir(DescreverPerigoDoChao(_perigoConfirmado, deRe), PrioridadeDaFala.Critica);
                TocarTomDoChao(_perigoConfirmado);
                _proximoTomDoChao = agora + IntervaloDoTomDoChaoMs;
                return;
            }

            if (Math.Abs(velocidade) > VelocidadeParaFrearNoChao && agora >= _proximoTomDoChao)
            {
                TocarTomDoChao(_perigoConfirmado);
                _proximoTomDoChao = agora + IntervaloDoTomDoChaoMs;
            }
        }

        private static string DescreverPerigoDoChao(PerigoDoChao perigo, bool deRe) =>
            deRe ? Texto.De("Água atrás.") : Texto.De("Água à frente.");

        /// <summary>
        /// Roda todo frame: controle desabilitado só vale no frame em que foi
        /// desabilitado. Freia andando; parado, só não deixa ir pro lado do perigo.
        /// </summary>
        private void SegurarAntesDoChao(float velocidade, bool deRe)
        {
            bool vale = _perigoConfirmado != PerigoDoChao.Nenhum && deRe == _chaoLidoDeRe
                && _config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Desligado;
            float rapidez = Math.Abs(velocidade);
            float parada = rapidez * rapidez / (2f * FreadaAntesDoChao) + rapidez * ReacaoAntesDoChao + FolgaAntesDoChao;
            if (!vale || _perigoDoChao.Distancia > parada)
                return;

            bool andando = rapidez > VelocidadeParaFrearNoChao;
            if (deRe)
            {
                // De ré, o freio é a ré: tirar ele corta a força, e o freio de mão para o carro.
                Game.DisableControlThisFrame(Control.VehicleBrake);
                if (andando)
                    Game.SetControlValueNormalized(Control.VehicleHandbrake, 1f);
            }
            else
            {
                Game.DisableControlThisFrame(Control.VehicleAccelerate);
                if (andando)
                {
                    Game.SetControlValueNormalized(Control.VehicleBrake, 1f);
                    _freio.AvisarEscritaDeFora();
                }
            }

            bool insistindo = deRe ? JogadorDandoRe() : JogadorAcelerando();
            if (!andando && insistindo && !_avisouSegurarNoChao)
            {
                _avisouSegurarNoChao = true;
                Fala.Pedir(deRe ? Texto.De("Água atrás. Vá pra frente.") : Texto.De("Água à frente. Dê ré."),
                    PrioridadeDaFala.Critica);
            }
        }

        /// <summary>Uma nota grave e longa, a mesma ideia do aviso de água a pé.</summary>
        private void TocarTomDoChao(PerigoDoChao perigo)
        {
            if (!_config.TonsDoAssistenteDeDirecao)
                return;

            Tons.Tocar(new Tom
            {
                Frequencia = 140f,
                Duracao = 0.45f,
                Onda = FormaDeOnda.Triangulo,
                Volume = Numeros.Limitar01(_config.VolumeDosTonsDoAssistente),
            });
        }

        private void EsquecerChaoNoCaminho()
        {
            _aguaNoCaminho.Zerar();
            _perigoConfirmado = PerigoDoChao.Nenhum;
            _perigoAvisado = PerigoDoChao.Nenhum;
            _avisouSegurarNoChao = false;
            _curvaDoCarro = 0f;
            _rumoLidoEm = 0;
        }
    }
}

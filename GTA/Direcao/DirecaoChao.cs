using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Água e queda no caminho do carro: olha à frente (ou atrás, de ré) pelo
    /// chão que o ChaoNoCaminho lê, avisa com fala e tom e, nos modos Assistivo e
    /// Completo, freia antes de chegar lá. Parado na beira, não deixa ir pra lá.
    /// O aviso vale em qualquer modo e velocidade; só o freio depende do modo.
    /// Barco e veículo anfíbio ficam de fora da água: pra eles água é caminho.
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

        /// <summary>
        /// A queda precisa durar mais: no começo de uma curva de serra ou de uma
        /// ponte torta, a reta à frente sai da pista por um instante.
        /// </summary>
        private const int QuedaConfirmadaMs = 600;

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

        /// <summary>Leitura do rumo mais velha que isso (menu aberto, frames lentos) não diz a curva de agora.</summary>
        private const int RumoVelhoDemaisMs = 3 * IntervaloDoChaoMs;


        private readonly Intervalo _leituraDoChao = new Intervalo(IntervaloDoChaoMs);
        private readonly Persistencia _aguaNoCaminho = new Persistencia();
        private readonly Persistencia _quedaNoCaminho = new Persistencia();
        private PerigoNoCaminho _perigoDoChao;
        private PerigoDoChao _perigoConfirmado;
        private bool _chaoLidoDeRe;
        private PerigoDoChao _perigoAvisado;
        private bool _avisadoDeRe;
        private int _ultimoPerigoDoChao;
        private int _proximoTomDoChao;
        private bool _avisouSegurarNoChao;

        /// <summary>No último frame, o aviso de água ou queda segurou o carro: ele não está preso, é o mod.</summary>
        private bool _chaoSegurando;

        private float _rumoAnteriorDoChao;
        private int _rumoLidoEm;
        private float _curvaDoCarro;

        private void TickChaoNoCaminho()
        {
            ConfiguracaoDaDirecao opcoes = _config.Direcao;
            bool ligado = (opcoes.AvisarAguaAFrente || opcoes.AvisarQuedaAFrente)
                && !_pilotoLigado && !Game.IsPaused && !MenuDePausaAberto;
            Vehicle veiculo = ligado ? CarroQueOJogadorDirige() : null;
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

        /// <summary>Pro anfíbio, água é caminho.</summary>
        private static bool AndaNaAgua(Vehicle veiculo) => veiculo.IsAmphibious || veiculo.IsSubmarineCar;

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
            {
                // O perigo da frente não vale pra trás.
                _aguaNoCaminho.Zerar();
                _quedaNoCaminho.Zerar();
            }

            var (minimo, maximo) = veiculo.Model.Dimensions;
            Vector3 partida = veiculo.GetOffsetPosition(new Vector3(0f, deRe ? minimo.Y : maximo.Y, minimo.Z));
            float rumo = veiculo.Heading + (deRe ? 180f : 0f);
            float alcance = Numeros.Limitar(Math.Abs(velocidade) * SegundosOlhadosNoCaminho,
                AlcanceMinimoNoCaminho, AlcanceMaximoNoCaminho);

            // Atrás da parede, da mureta ou do carro que o freio automático já vê, o chão não é caminho.
            if (!deRe && Game.GameTime <= _resultadoValidoAte)
                alcance = Math.Min(alcance, _distanciaAoObstaculo);

            bool procurarAgua = _config.Direcao.AvisarAguaAFrente && !AndaNaAgua(veiculo);
            _perigoDoChao = ChaoNoCaminho.Olhar(veiculo, partida, rumo, CurvaDoCarro(veiculo, velocidade), alcance,
                procurarAgua, _config.Direcao.AvisarQuedaAFrente);
            _chaoLidoDeRe = deRe;

            int agora = Game.GameTime;
            bool agua = _aguaNoCaminho.Durou(_perigoDoChao.Tipo == PerigoDoChao.Agua, agora, AguaConfirmadaMs);
            bool queda = _quedaNoCaminho.Durou(_perigoDoChao.Tipo == PerigoDoChao.Queda, agora, QuedaConfirmadaMs);
            _perigoConfirmado = queda ? PerigoDoChao.Queda : agua ? PerigoDoChao.Agua : PerigoDoChao.Nenhum;
        }

        /// <summary>
        /// Graus de rumo por metro, pela virada do carro desde a última leitura.
        /// Medido, e não tirado do ângulo da roda: moto inclina em vez de virar a roda.
        /// </summary>
        private float CurvaDoCarro(Vehicle veiculo, float velocidade)
        {
            int agora = Game.GameTime;
            float rumo = veiculo.Heading;
            int passou = agora - _rumoLidoEm;
            float virou = (rumo - _rumoAnteriorDoChao + 540f) % 360f - 180f;
            _rumoAnteriorDoChao = rumo;
            _rumoLidoEm = agora;

            float rapidez = Math.Abs(velocidade);
            if (passou <= 0 || passou > RumoVelhoDemaisMs || rapidez < VelocidadeParaMedirCurva)
            {
                _curvaDoCarro = 0f;
                return 0f;
            }

            // De ré o carro anda pro lado contrário, mas o caminho vira pro mesmo lado que o rumo.
            float segundos = passou / 1000f;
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
                    + _perigoDoChao.Distancia.ToString("F1") + " m, altura " + _perigoDoChao.Altura.ToString("F1")
                    + " m, " + velocidade.ToString("F1") + " m/s.");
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

        private static string DescreverPerigoDoChao(PerigoDoChao perigo, bool deRe)
        {
            if (perigo == PerigoDoChao.Queda)
                return deRe ? Texto.De("Queda atrás.") : Texto.De("Queda à frente.");
            return deRe ? Texto.De("Água atrás.") : Texto.De("Água à frente.");
        }

        private static string PedirOutroLado(PerigoDoChao perigo, bool deRe)
        {
            if (perigo == PerigoDoChao.Queda)
                return deRe ? Texto.De("Queda atrás. Vá pra frente.") : Texto.De("Queda à frente. Dê ré.");
            return deRe ? Texto.De("Água atrás. Vá pra frente.") : Texto.De("Água à frente. Dê ré.");
        }

        /// <summary>
        /// Roda todo frame: controle desabilitado só vale no frame em que foi
        /// desabilitado. Freia andando e, andando ou parado, puxa o freio de mão:
        /// sem ele, numa rampa de barco o carro parado desceria sozinho, o mod
        /// frearia de novo, e o carro ficaria indo e voltando até a água.
        /// </summary>
        private void SegurarAntesDoChao(float velocidade, bool deRe)
        {
            _chaoSegurando = false;
            bool vale = _perigoConfirmado != PerigoDoChao.Nenhum && deRe == _chaoLidoDeRe
                && _config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Desligado;
            float rapidez = Math.Abs(velocidade);
            float parada = rapidez * rapidez / (2f * FreadaAntesDoChao) + rapidez * ReacaoAntesDoChao + FolgaAntesDoChao;
            if (!vale || _perigoDoChao.Distancia > parada)
                return;

            // Aqui o carro só pode estar indo pro perigo ou parado: indo pro outro lado, a leitura é do outro lado.
            _chaoSegurando = true;
            bool andando = rapidez > VelocidadeParaFrearNoChao;
            Game.SetControlValueNormalized(Control.VehicleHandbrake, 1f);
            if (deRe)
            {
                // De ré, o freio é a ré: tirar ele corta a força.
                Game.DisableControlThisFrame(Control.VehicleBrake);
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
                Fala.Pedir(PedirOutroLado(_perigoConfirmado, deRe), PrioridadeDaFala.Critica);
            }
        }

        /// <summary>
        /// A mesma ideia dos avisos a pé: água é uma nota grave e longa; queda, uma
        /// nota que despenca. Os dois são longos, pra não se confundirem com os bipes curtos da batida.
        /// </summary>
        private void TocarTomDoChao(PerigoDoChao perigo)
        {
            if (!_config.TonsDoAssistenteDeDirecao)
                return;

            var tom = perigo == PerigoDoChao.Queda
                ? new Tom { Frequencia = 900f, FrequenciaFinal = 220f, Duracao = 0.4f, Onda = FormaDeOnda.Seno }
                : new Tom { Frequencia = 140f, Duracao = 0.45f, Onda = FormaDeOnda.Triangulo };
            tom.Volume = Numeros.Limitar01(_config.VolumeDosTonsDoAssistente);
            Tons.Tocar(tom);
        }

        private void EsquecerChaoNoCaminho()
        {
            _aguaNoCaminho.Zerar();
            _quedaNoCaminho.Zerar();
            _perigoConfirmado = PerigoDoChao.Nenhum;
            _perigoAvisado = PerigoDoChao.Nenhum;
            _avisouSegurarNoChao = false;
            _chaoSegurando = false;
            _curvaDoCarro = 0f;
            _rumoLidoEm = 0;
        }
    }
}

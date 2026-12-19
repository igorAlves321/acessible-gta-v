using System;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Ajustes do radar, dentro do gtaAcessivel.json.</summary>
    public class ConfiguracaoDoRadar
    {
        public bool Ligado { get; set; } = true;

        /// <summary>
        /// Quanto o radar bipa: 1 = só quando está quase encostando,
        /// 2 = a coisa mais perto, 3 = todas as zonas (as outras na metade do ritmo).
        /// </summary>
        public int Detalhe { get; set; } = 2;

        /// <summary>Até onde o radar olha a pé, em metros (correndo, 25% a mais).</summary>
        public float AlcanceAPe { get; set; } = 8f;

        /// <summary>Volume dos bipes, de 0 a 1.</summary>
        public float Volume { get; set; } = 0.5f;

        // Nota de cada tipo de coisa, em Hz.
        public float NotaPessoa { get; set; } = 440f;
        public float NotaCarroAndando { get; set; } = 620f;
        public float NotaCarroParado { get; set; } = 480f;
        public float NotaParede { get; set; } = 330f;
        public float NotaObstaculoBaixo { get; set; } = 1320f;
    }

    /// <summary>
    /// Radar de bipes: olha à esquerda, à frente, à direita e atrás e bipa o
    /// que tem lá. O ritmo é a distância (mais rápido = mais perto), a nota é
    /// o tipo da coisa, o lado do fone é o lado dela, e a nota desliza pra cima
    /// quando ela se aproxima e pra baixo quando se afasta. Atrás só bipa
    /// andando de ré, uma oitava abaixo e em dois toques.
    ///
    /// NumPad Barra pergunta em vez de ouvir: um toque fala o que tem em volta,
    /// dois toques varrem a frente atrás de passagem, segurar fala onde você está.
    /// </summary>
    public partial class ModPrincipal
    {
        private enum TipoDeObstaculo
        {
            Nada,
            Pessoa,
            Veiculo,
            Parede,
            Baixo,
        }

        private sealed class ZonaDoRadar
        {
            public readonly string Nome;
            public TipoDeObstaculo Tipo;
            public string NomeDaCoisa;
            public float Distancia;
            public float DistanciaRelativa; // 0 = encostado, 1 = no limite do alcance
            public float Lado;              // -1 esquerda, 1 direita
            public float Aproximacao;       // m/s, positivo = chegando perto
            public bool VeiculoAndando;
            public bool Movendo;
            public int Faixa = -1;          // -1 nada, 0 longe ... 3 perto, 4 quase encostando
            public int ProximoBipe;
            public int BipesIguais;
            public float DistanciaAnterior = -1f;

            public ZonaDoRadar(string nome)
            {
                Nome = nome;
            }

            public void Limpar()
            {
                Tipo = TipoDeObstaculo.Nada;
                NomeDaCoisa = null;
                Faixa = -1;
                BipesIguais = 0;
                DistanciaAnterior = -1f;
                Aproximacao = 0f;
                VeiculoAndando = false;
                Movendo = false;
            }
        }

        /// <summary>O que a varredura achou numa zona, antes de virar estado.</summary>
        private struct Candidato
        {
            public TipoDeObstaculo Tipo;
            public string Nome;
            public float Distancia;
            public float Lado;
            public Entity Entidade;
        }

        private const int ZonaEsquerda = 0, ZonaFrente = 1, ZonaDireita = 2, ZonaAtras = 3;

        // Ritmo de cada faixa de distância, em ms entre bipes (longe -> encostando).
        private static readonly int[] RitmoPorFaixa = { 650, 420, 260, 140, 70 };

        // Coisa parada que já bipou isso tudo do mesmo jeito passa a só lembrar que está ali.
        private const int BipesAteAcalmar = 4;
        private const int RitmoDeLembrete = 1200;
        private const int IntervaloMinimoEntreBipes = 80;

        private const int JanelaDoDuploToque = 300;
        private const int TempoParaSegurar = 600;

        private const float AlcanceDoLeque = 12f;
        private const int EsperaDoLeque = 700;

        private readonly ZonaDoRadar[] _zonas =
        {
            new ZonaDoRadar("Esquerda"), new ZonaDoRadar("Frente"),
            new ZonaDoRadar("Direita"), new ZonaDoRadar("Atrás"),
        };

        // Sondas de parede: frente, diagonais, lados, baixa e trás.
        private readonly Sonda _sondaFrente = new Sonda();
        private readonly Sonda _sondaDiagonalEsquerda = new Sonda();
        private readonly Sonda _sondaDiagonalDireita = new Sonda();
        private readonly Sonda _sondaLadoEsquerdo = new Sonda();
        private readonly Sonda _sondaLadoDireito = new Sonda();
        private readonly Sonda _sondaBaixa = new Sonda();
        private readonly Sonda _sondaTras = new Sonda();

        private int _ultimaVarredura;
        private int _ultimoBipe;
        private bool _radarNoCarro;
        private bool _andandoDeRe;
        private float _velocidadeDoRadar;
        private float _alcanceDoRadar = 8f;
        private bool _avisouErroDoRadar;

        // Tecla de consulta (toque, dois toques, segurar).
        private bool _consultaApertada;
        private bool _consultaSegurada;
        private int _consultaApertadaEm;
        private bool _toquePendente;
        private int _toquePendenteEm;

        // "O que tem à frente": leque de 8 sondas da esquerda pra direita.
        private readonly Sonda[] _leque = new Sonda[8];
        private bool _lequeAtivo;
        private int _lequeIniciadoEm;
        private int _lequeIniciadoEmJogo;

        /// <summary>Chamado a cada tick pelo ModPrincipal.</summary>
        private void TickRadar()
        {
            int agora = Environment.TickCount;

            try
            {
                TickConsultaDoRadar(agora);

                if (!_config.Radar.Ligado || !PodeUsarRadarAgora())
                    return;

                // Se a saída de som não abrir, Tons já avisa por voz e no log.
                if (!Tons.Iniciar())
                    return;

                int intervalo = _radarNoCarro ? 50 : 100;
                if (agora - _ultimaVarredura >= intervalo)
                {
                    float segundos = _ultimaVarredura == 0 ? 0.1f : (agora - _ultimaVarredura) / 1000f;
                    _ultimaVarredura = agora;
                    VarrerRadar(Math.Max(0.03f, Math.Min(0.5f, segundos)));
                }

                TocarBipesDoRadar(agora);
            }
            catch (Exception ex)
            {
                Log.Erro("Erro no radar.", ex);
                if (!_avisouErroDoRadar)
                {
                    _avisouErroDoRadar = true;
                    Fala.Pedir("Erro no radar. Veja o log.", PrioridadeDaFala.Critica);
                }
            }
        }

        private static bool PodeUsarRadarAgora()
        {
            Ped eu = Game.Player.Character;
            return !Game.IsPaused
                && !Game.IsLoading
                && eu.Exists()
                && !eu.IsDead
                && !Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING)
                && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
        }

        private void LigarDesligarRadar()
        {
            _config.Radar.Ligado = !_config.Radar.Ligado;
            _config.Salvar();
            if (!_config.Radar.Ligado)
            {
                foreach (var zona in _zonas)
                    zona.Limpar();
            }
            Fala.Pedir(_config.Radar.Ligado ? "Radar ligado." : "Radar desligado.");
        }

        // ------------------------------------------------------------------
        // Varredura
        // ------------------------------------------------------------------

        private void VarrerRadar(float segundosDesdeAUltima)
        {
            Ped eu = Game.Player.Character;
            Vehicle carro = eu.CurrentVehicle;
            bool noCarro = carro != null && carro.Exists();

            if (noCarro != _radarNoCarro)
            {
                // Trocou entre a pé e carro: leituras antigas não valem mais.
                foreach (var zona in _zonas)
                    zona.Limpar();
                foreach (var sonda in new[] { _sondaFrente, _sondaDiagonalEsquerda, _sondaDiagonalDireita,
                    _sondaLadoEsquerdo, _sondaLadoDireito, _sondaBaixa, _sondaTras })
                    sonda.Zerar();
            }
            _radarNoCarro = noCarro;

            Entity corpo = noCarro ? (Entity)carro : eu;
            Vector3 posicao = corpo.Position;
            Vector3 frente = PlanoDoChao(corpo.ForwardVector);
            Vector3 direita = new Vector3(frente.Y, -frente.X, 0f);
            Vector3 velocidade = corpo.Velocity;
            _velocidadeDoRadar = velocidade.Length();

            float limiteDeRe = noCarro ? 1f : 0.5f;
            _andandoDeRe = _velocidadeDoRadar > limiteDeRe
                && Vector3.Dot(frente, PlanoDoChao(velocidade)) < -0.3f;

            // Metade do comprimento e da largura do carro: as distâncias contam a
            // partir da lataria, não do meio do carro.
            float meioComprimento = 0f, meiaLargura = 0f;
            if (noCarro)
            {
                var (cantoTraseiro, cantoDianteiro) = carro.Model.Dimensions;
                Vector3 tamanho = cantoDianteiro - cantoTraseiro;
                meioComprimento = Math.Max(1f, tamanho.Y / 2f);
                meiaLargura = Math.Max(0.6f, tamanho.X / 2f);
                _alcanceDoRadar = LimitarNoRadar(12f + _velocidadeDoRadar * 2.2f, 12f, 80f);
            }
            else
            {
                _alcanceDoRadar = Math.Max(2f, _config.Radar.AlcanceAPe);
                if (Function.Call<bool>(Hash.IS_PED_SPRINTING, eu))
                    _alcanceDoRadar *= 1.25f;
            }

            var achados = new Candidato[4];
            for (int i = 0; i < 4; i++)
                achados[i].Distancia = float.MaxValue;

            // --- Pessoas e veículos (pela lista do jogo, sem raio) ---
            foreach (Ped pessoa in World.GetNearbyPeds(posicao, _alcanceDoRadar + 3f))
            {
                if (pessoa == null || !pessoa.Exists() || pessoa == eu || pessoa.IsDead)
                    continue;
                if (pessoa.IsInVehicle())
                    continue; // quem está dentro de carro já conta como o carro

                ConsiderarEntidade(achados, pessoa, TipoDeObstaculo.Pessoa, "pessoa",
                    posicao, frente, direita, noCarro, meioComprimento, meiaLargura);
            }

            foreach (Vehicle veiculo in World.GetNearbyVehicles(posicao, _alcanceDoRadar + 6f))
            {
                if (veiculo == null || !veiculo.Exists() || (noCarro && veiculo == carro))
                    continue;

                string nome = veiculo.LocalizedName;
                if (string.IsNullOrWhiteSpace(nome) || nome == "NULL")
                    nome = "veículo";

                ConsiderarEntidade(achados, veiculo, TipoDeObstaculo.Veiculo, nome,
                    posicao, frente, direita, noCarro, meioComprimento, meiaLargura);
            }

            // --- Paredes, postes, cercas (sondas) ---
            if (noCarro)
                VarrerParedesNoCarro(achados, carro, posicao, frente, direita, meioComprimento, meiaLargura);
            else
                VarrerParedesAPe(achados, eu, posicao, frente, direita);

            for (int i = 0; i < 4; i++)
                AtualizarZona(_zonas[i], achados[i], noCarro, segundosDesdeAUltima);
        }

        private void ConsiderarEntidade(Candidato[] achados, Entity entidade, TipoDeObstaculo tipo, string nome,
            Vector3 posicao, Vector3 frente, Vector3 direita, bool noCarro, float meioComprimento, float meiaLargura)
        {
            Vector3 ate = PlanoDoChao(entidade.Position - posicao, normalizar: false);
            float distancia = ate.Length();
            if (distancia < 0.01f)
                return;

            Vector3 rumo = ate / distancia;
            float naFrente = Vector3.Dot(frente, rumo);
            float naDireita = Vector3.Dot(direita, rumo);

            if (noCarro)
            {
                // Tira o pedaço do nosso próprio carro na direção da coisa.
                distancia -= Math.Abs(naFrente) * meioComprimento + Math.Abs(naDireita) * meiaLargura;
                distancia = Math.Max(0.1f, distancia);
            }

            if (distancia > _alcanceDoRadar)
                return;

            int zona = ZonaDaDirecao(naFrente, naDireita, noCarro);
            Propor(achados, zona, tipo, nome, distancia, naDireita, entidade);
        }

        private static int ZonaDaDirecao(float naFrente, float naDireita, bool noCarro)
        {
            // A pé a frente é um cone mais estreito (uns 45 graus pra cada lado),
            // pra não confundir quem está do lado com quem está no caminho.
            float limiteDaFrente = noCarro ? 0.5f : 0.7f;
            if (naFrente > limiteDaFrente)
                return ZonaFrente;
            if (naFrente < -0.5f)
                return ZonaAtras;
            return naDireita < 0f ? ZonaEsquerda : ZonaDireita;
        }

        private static void Propor(Candidato[] achados, int zona, TipoDeObstaculo tipo, string nome,
            float distancia, float lado, Entity entidade)
        {
            if (distancia >= achados[zona].Distancia)
                return;

            achados[zona] = new Candidato
            {
                Tipo = tipo,
                Nome = nome,
                Distancia = distancia,
                Lado = lado,
                Entidade = entidade,
            };
        }

        private void VarrerParedesAPe(Candidato[] achados, Ped eu, Vector3 posicao, Vector3 frente, Vector3 direita)
        {
            // Altura dos pés, pra lançar as sondas na altura do peito e do joelho.
            float altura = eu.HeightAboveGround;
            float pes = altura > 0f && altura < 3f ? posicao.Z - altura : posicao.Z - 1f;
            Vector3 peito = new Vector3(posicao.X, posicao.Y, pes + 1.0f);
            Vector3 joelho = new Vector3(posicao.X, posicao.Y, pes + 0.45f);

            const IntersectFlags camadas = IntersectFlags.Map | IntersectFlags.Objects;
            const float raioDoCorpo = 0.35f;
            float alcance = _alcanceDoRadar;
            float alcanceDoLado = Math.Min(alcance, 6f);

            Vector3 diagonalEsquerda = Vector3.Normalize(frente - direita);
            Vector3 diagonalDireita = Vector3.Normalize(frente + direita);

            _sondaFrente.Atualizar(peito, frente, alcance, raioDoCorpo, camadas, eu);
            _sondaDiagonalEsquerda.Atualizar(peito, diagonalEsquerda, alcance, raioDoCorpo, camadas, eu);
            _sondaDiagonalDireita.Atualizar(peito, diagonalDireita, alcance, raioDoCorpo, camadas, eu);
            _sondaLadoEsquerdo.Atualizar(peito, -direita, alcanceDoLado, raioDoCorpo, camadas, eu);
            _sondaLadoDireito.Atualizar(peito, direita, alcanceDoLado, raioDoCorpo, camadas, eu);
            _sondaTras.Atualizar(peito, -frente, alcanceDoLado, raioDoCorpo, camadas, eu);
            // Sonda fina na altura do joelho: hidrante, frade, mureta. Começa uns
            // 20 cm acima do chão pra meio-fio não contar.
            _sondaBaixa.Atualizar(joelho, frente, Math.Min(alcance, 6f), 0.25f, camadas, eu);

            ProporParede(achados, ZonaFrente, _sondaFrente, "obstáculo", 0f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaEsquerda, _sondaDiagonalEsquerda, "obstáculo", -0.7f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaDireita, _sondaDiagonalDireita, "obstáculo", 0.7f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaEsquerda, _sondaLadoEsquerdo, "parede", -1f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaDireita, _sondaLadoDireito, "parede", 1f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaAtras, _sondaTras, "parede", 0f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaFrente, _sondaBaixa, "obstáculo baixo", 0f, pes, TipoDeObstaculo.Baixo);
        }

        private void VarrerParedesNoCarro(Candidato[] achados, Vehicle carro, Vector3 posicao,
            Vector3 frente, Vector3 direita, float meioComprimento, float meiaLargura)
        {
            const IntersectFlags camadas = IntersectFlags.Map | IntersectFlags.Objects;
            float raio = Math.Min(meiaLargura, 1f);
            float alcance = _alcanceDoRadar;
            float pes = posicao.Z - Math.Max(0.3f, carro.HeightAboveGround);

            Vector3 paraChoqueDaFrente = posicao + frente * meioComprimento;
            Vector3 paraChoqueDeTras = posicao - frente * meioComprimento;

            // Diagonais a uns 30 graus, mais curtas: pegam a curva e a lateral da pista.
            Vector3 diagonalEsquerda = Vector3.Normalize(frente * 1.7f - direita);
            Vector3 diagonalDireita = Vector3.Normalize(frente * 1.7f + direita);

            _sondaFrente.Atualizar(paraChoqueDaFrente, frente, alcance, raio, camadas, carro);
            _sondaDiagonalEsquerda.Atualizar(paraChoqueDaFrente - direita * (meiaLargura * 0.5f),
                diagonalEsquerda, alcance * 0.6f, raio * 0.6f, camadas, carro);
            _sondaDiagonalDireita.Atualizar(paraChoqueDaFrente + direita * (meiaLargura * 0.5f),
                diagonalDireita, alcance * 0.6f, raio * 0.6f, camadas, carro);
            _sondaTras.Atualizar(paraChoqueDeTras, -frente, 15f, raio, camadas, carro);

            ProporParede(achados, ZonaFrente, _sondaFrente, "obstáculo", 0f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaEsquerda, _sondaDiagonalEsquerda, "obstáculo", -0.7f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaDireita, _sondaDiagonalDireita, "obstáculo", 0.7f, pes, TipoDeObstaculo.Parede);
            ProporParede(achados, ZonaAtras, _sondaTras, "obstáculo", 0f, pes, TipoDeObstaculo.Parede);
        }

        private static void ProporParede(Candidato[] achados, int zona, Sonda sonda, string nome,
            float lado, float alturaDosPes, TipoDeObstaculo tipo)
        {
            if (!BatidaQueAtrapalha(sonda, alturaDosPes))
                return;

            Propor(achados, zona, tipo, nome, Math.Max(0.1f, sonda.Distancia), lado, null);
        }

        /// <summary>
        /// A sonda bateu em algo que bloqueia o caminho? Chão e rampa (superfície
        /// virada pra cima) não contam, nem teto e marquise bem acima da cabeça.
        /// Leitura velha (o jogo não respondeu há mais de 0,6 s) também não.
        /// </summary>
        private static bool BatidaQueAtrapalha(Sonda sonda, float alturaDosPes)
        {
            if (sonda.Distancia < 0f || sonda.LidaEm == 0 || Game.GameTime - sonda.LidaEm > 600)
                return false;

            Vector3 normal = sonda.NormalDaBatida;
            if (normal.Z > 0.7f)
                return false;
            if (sonda.PontoDaBatida.Z - alturaDosPes > 2.4f && Math.Abs(normal.Z) > 0.85f)
                return false;

            return true;
        }

        private void AtualizarZona(ZonaDoRadar zona, Candidato achado, bool noCarro, float segundos)
        {
            if (achado.Tipo == TipoDeObstaculo.Nada || achado.Distancia > _alcanceDoRadar)
            {
                zona.Limpar();
                return;
            }

            float relativa = LimitarNoRadar(achado.Distancia / _alcanceDoRadar, 0f, 1f);
            int faixa = relativa > 0.75f ? 0 : relativa > 0.5f ? 1 : relativa > 0.25f ? 2 : 3;

            bool encostando = noCarro
                ? achado.Distancia < 1f || (_velocidadeDoRadar > 1f && achado.Distancia / _velocidadeDoRadar < 1f)
                : achado.Distancia < 0.8f;
            if (encostando)
                faixa = 4;

            // Velocidade de aproximação pela variação da distância entre varreduras.
            float aproximacao = 0f;
            if (zona.DistanciaAnterior >= 0f && zona.Tipo == achado.Tipo)
                aproximacao = LimitarNoRadar((zona.DistanciaAnterior - achado.Distancia) / segundos, -30f, 30f);
            // Suaviza: uma leitura ruim não pode virar um deslize enorme.
            zona.Aproximacao = zona.Aproximacao * 0.5f + aproximacao * 0.5f;
            zona.DistanciaAnterior = achado.Distancia;

            bool movendo = false;
            if (achado.Entidade != null && achado.Entidade.Exists())
                movendo = achado.Entidade.Velocity.Length() > 1f;
            zona.Movendo = movendo;
            zona.VeiculoAndando = movendo && achado.Tipo == TipoDeObstaculo.Veiculo;

            zona.NomeDaCoisa = achado.Nome;
            zona.Distancia = achado.Distancia;
            zona.DistanciaRelativa = relativa;
            zona.Lado = achado.Lado;

            if (faixa != zona.Faixa || achado.Tipo != zona.Tipo)
            {
                // Mudou de faixa ou de tipo: bipa já no próximo tick.
                zona.Faixa = faixa;
                zona.Tipo = achado.Tipo;
                zona.BipesIguais = 0;
                zona.ProximoBipe = 0;
            }
        }

        // ------------------------------------------------------------------
        // Bipes
        // ------------------------------------------------------------------

        private void TocarBipesDoRadar(int agora)
        {
            int detalhe = _config.Radar.Detalhe;
            if (detalhe <= 0)
                return;

            // Menu de pausa aberto pelo leitor: o jogo não pausa, mas o radar fica quieto.
            if (MenuDePausaAberto)
                return;

            // Uma voz por vez: bipa a zona mais urgente. Coisa andando pesa o dobro.
            int vencedora = -1;
            float melhor = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (!ZonaPodeBipar(i, detalhe))
                    continue;
                float urgencia = _zonas[i].DistanciaRelativa / (_zonas[i].Movendo ? 2f : 1f);
                if (urgencia < melhor)
                {
                    melhor = urgencia;
                    vencedora = i;
                }
            }
            if (vencedora < 0)
                return;

            // Com o assistente de direção ligado, quem avisa da frente no dia a dia
            // é ele. O radar só bipa quando a coisa já está perto (menos de 30% do
            // alcance ou uns 4 segundos), pra não tocar por cima dos tons dele.
            if (_radarNoCarro && !_pilotoLigado
                && _config.ModoDoAssistenteDeDirecao == ModoDoAssistente.Assistivo)
            {
                ZonaDoRadar principal = _zonas[vencedora];
                float segundosAteBater = principal.Distancia / Math.Max(_velocidadeDoRadar, 1f);
                if (principal.Faixa < 4 && principal.DistanciaRelativa >= 0.3f && segundosAteBater >= 4f)
                    return;
            }

            for (int i = 0; i < 4; i++)
            {
                bool principal = i == vencedora;
                if (!principal && detalhe < 3)
                    continue;
                if (!ZonaPodeBipar(i, detalhe))
                    continue;

                ZonaDoRadar zona = _zonas[i];
                if (zona.ProximoBipe != 0 && agora - zona.ProximoBipe < 0)
                    continue;
                if (agora - _ultimoBipe < IntervaloMinimoEntreBipes)
                    continue;

                TocarBipeDaZona(i, zona);
                _ultimoBipe = agora;
                zona.BipesIguais++;

                int ritmo = !zona.Movendo && zona.BipesIguais > BipesAteAcalmar
                    ? RitmoDeLembrete
                    : RitmoPorFaixa[zona.Faixa];
                if (!principal)
                    ritmo *= 2;
                zona.ProximoBipe = agora + ritmo;
            }
        }

        private bool ZonaPodeBipar(int i, int detalhe)
        {
            ZonaDoRadar zona = _zonas[i];
            if (zona.Faixa < 0)
                return false;
            if (i == ZonaAtras && !_andandoDeRe)
                return false;
            if (detalhe == 1 && zona.Faixa < 4)
                return false;
            return true;
        }

        private void TocarBipeDaZona(int indice, ZonaDoRadar zona)
        {
            float nota = NotaDoTipo(zona);
            // Desliza até 3 semitons: pra cima chegando perto, pra baixo se afastando.
            float semitons = LimitarNoRadar(zona.Aproximacao * 0.5f, -3f, 3f);
            float notaFinal = nota * (float)Math.Pow(2.0, semitons / 12.0);

            bool curto = zona.Tipo == TipoDeObstaculo.Baixo
                || (zona.Tipo == TipoDeObstaculo.Veiculo && !zona.VeiculoAndando);

            var tom = new Tom
            {
                Frequencia = nota,
                FrequenciaFinal = notaFinal,
                Duracao = curto ? 0.035f : 0.06f,
                Volume = (zona.Faixa >= 4 ? 0.9f : 0.55f) * LimitarNoRadar(_config.Radar.Volume, 0f, 1f),
                Lado = LimitarNoRadar(zona.Lado * 1.4f, -1f, 1f),
                Onda = OndaDoTipo(zona.Tipo),
            };

            if (indice == ZonaAtras)
            {
                // Atrás: no meio, uma oitava abaixo e em dois toques curtos.
                tom.Frequencia /= 2f;
                tom.FrequenciaFinal /= 2f;
                tom.Duracao = 0.035f;
                tom.Lado = 0f;
                Tons.Tocar(tom);
                tom.Atraso = 0.07f;
            }

            Tons.Tocar(tom);
        }

        private float NotaDoTipo(ZonaDoRadar zona)
        {
            var radar = _config.Radar;
            switch (zona.Tipo)
            {
                case TipoDeObstaculo.Pessoa:
                    return radar.NotaPessoa;
                case TipoDeObstaculo.Veiculo:
                    return zona.VeiculoAndando ? radar.NotaCarroAndando : radar.NotaCarroParado;
                case TipoDeObstaculo.Baixo:
                    return radar.NotaObstaculoBaixo;
                default:
                    return radar.NotaParede;
            }
        }

        private static FormaDeOnda OndaDoTipo(TipoDeObstaculo tipo)
        {
            switch (tipo)
            {
                case TipoDeObstaculo.Pessoa:
                    return FormaDeOnda.Triangulo;   // macio
                case TipoDeObstaculo.Veiculo:
                    return FormaDeOnda.DenteDeSerra; // áspero, chama atenção
                default:
                    return FormaDeOnda.Quadrada;
            }
        }

        // ------------------------------------------------------------------
        // Consulta: NumPad Barra (toque, dois toques, segurar)
        // ------------------------------------------------------------------

        /// <summary>A tecla de consulta desceu. O resto é decidido no tick, quando ela sobe.</summary>
        private void ApertouConsultaDoRadar()
        {
            if (_consultaApertada)
                return; // repetição do Windows enquanto a tecla está segurada

            _consultaApertada = true;
            _consultaSegurada = false;
            _consultaApertadaEm = Environment.TickCount;
        }

        private void TickConsultaDoRadar(int agora)
        {
            if (_consultaApertada)
            {
                if (!Game.IsKeyPressed(TeclaDeConsulta()))
                {
                    _consultaApertada = false;
                    if (!_consultaSegurada)
                    {
                        if (_toquePendente && agora - _toquePendenteEm < JanelaDoDuploToque)
                        {
                            _toquePendente = false;
                            FalarOQueTemAFrente();
                        }
                        else
                        {
                            _toquePendente = true;
                            _toquePendenteEm = agora;
                        }
                    }
                }
                else if (!_consultaSegurada && agora - _consultaApertadaEm >= TempoParaSegurar)
                {
                    _consultaSegurada = true;
                    _toquePendente = false;
                    FalarOndeEstou();
                }
            }

            if (_toquePendente && agora - _toquePendenteEm >= JanelaDoDuploToque)
            {
                _toquePendente = false;
                FalarEmVolta();
            }

            if (_lequeAtivo)
                TickLeque(agora);
        }

        private Keys TeclaDeConsulta()
        {
            if (_config.Teclas.TryGetValue(Acoes.ConsultarRadar, out string texto)
                && Teclas.TentarLer(texto, out Keys tecla))
                return tecla & Keys.KeyCode;
            return Keys.Divide;
        }

        /// <summary>Um toque: a coisa mais perto em cada direção, começando pela frente.</summary>
        private void FalarEmVolta()
        {
            if (!_config.Radar.Ligado)
            {
                Fala.Pedir("Radar desligado.");
                return;
            }

            Fala.Pedir("Frente: " + DescreverZona(_zonas[ZonaFrente])
                + ". Direita: " + DescreverZona(_zonas[ZonaDireita])
                + ". Atrás: " + DescreverZona(_zonas[ZonaAtras])
                + ". Esquerda: " + DescreverZona(_zonas[ZonaEsquerda]) + ".");
        }

        private static string DescreverZona(ZonaDoRadar zona)
        {
            if (zona.Faixa < 0 || zona.Tipo == TipoDeObstaculo.Nada)
                return "livre";

            string texto = (zona.NomeDaCoisa ?? "obstáculo") + ", " + MetrosDoRadar(zona.Distancia);
            if (zona.Tipo == TipoDeObstaculo.Veiculo && !zona.VeiculoAndando)
                texto += ", parado";
            else if ((zona.Tipo == TipoDeObstaculo.Veiculo || zona.Tipo == TipoDeObstaculo.Pessoa) && zona.Aproximacao > 1f)
                texto += ", se aproximando";
            return texto;
        }

        /// <summary>Segurar: rua, bairro e pra onde você está virado.</summary>
        private void FalarOndeEstou()
        {
            Ped eu = Game.Player.Character;
            Vehicle carro = eu.CurrentVehicle;
            Entity corpo = carro != null && carro.Exists() ? (Entity)carro : eu;
            Fala.Pedir(DescreverLugar(corpo.Position) + ". Virado para o " + PontoCardealDoRadar(corpo.Heading) + ".");
        }

        /// <summary>
        /// Dois toques: a pé, lança 8 sondas em leque da esquerda pra direita e
        /// fala quanto está livre à frente e onde tem passagem (porta, beco,
        /// vão entre carros). No carro, fala só a frente.
        /// </summary>
        private void FalarOQueTemAFrente()
        {
            if (!_config.Radar.Ligado)
            {
                Fala.Pedir("Radar desligado.");
                return;
            }

            Ped eu = Game.Player.Character;
            if (eu.CurrentVehicle != null && eu.CurrentVehicle.Exists())
            {
                Fala.Pedir("Frente: " + DescreverZona(_zonas[ZonaFrente]) + ".");
                return;
            }

            if (_lequeAtivo)
                return;

            Vector3 posicao = eu.Position;
            float altura = eu.HeightAboveGround;
            float pes = altura > 0f && altura < 3f ? posicao.Z - altura : posicao.Z - 1f;
            Vector3 peito = new Vector3(posicao.X, posicao.Y, pes + 1.0f);
            Vector3 frente = PlanoDoChao(eu.ForwardVector);
            Vector3 direita = new Vector3(frente.Y, -frente.X, 0f);

            for (int i = 0; i < _leque.Length; i++)
            {
                if (_leque[i] == null)
                    _leque[i] = new Sonda();
                _leque[i].Zerar();

                double angulo = AnguloDoLeque(i) * Math.PI / 180.0;
                Vector3 direcao = frente * (float)Math.Cos(angulo) + direita * (float)Math.Sin(angulo);
                _leque[i].Lancar(peito, direcao, AlcanceDoLeque, 0.35f,
                    IntersectFlags.Map | IntersectFlags.Objects, eu);
            }

            _lequeAtivo = true;
            _lequeIniciadoEm = Environment.TickCount;
            _lequeIniciadoEmJogo = Game.GameTime;
            TickLeque(_lequeIniciadoEm);
        }

        /// <summary>De -90 (esquerda) a 90 graus (direita), espaçados por igual.</summary>
        private static double AnguloDoLeque(int i)
        {
            return -90.0 + i * (180.0 / 7.0);
        }

        private void TickLeque(int agora)
        {
            bool faltando = false;
            foreach (Sonda sonda in _leque)
            {
                sonda.Recolher();
                if (sonda.Aguardando)
                    faltando = true;
            }

            if (faltando && agora - _lequeIniciadoEm < EsperaDoLeque)
                return;

            _lequeAtivo = false;

            float pes = 0f;
            Ped eu = Game.Player.Character;
            if (eu.Exists())
            {
                float altura = eu.HeightAboveGround;
                pes = altura > 0f && altura < 3f ? eu.Position.Z - altura : eu.Position.Z - 1f;
            }

            var distancias = new float[_leque.Length];
            int semResposta = 0;
            for (int i = 0; i < _leque.Length; i++)
            {
                Sonda sonda = _leque[i];
                if (sonda.LidaEm == 0 || sonda.LidaEm < _lequeIniciadoEmJogo)
                    semResposta++;
                distancias[i] = sonda.LidaEm >= _lequeIniciadoEmJogo && BatidaQueAtrapalha(sonda, pes)
                    ? sonda.Distancia
                    : AlcanceDoLeque;
            }

            if (semResposta == _leque.Length)
            {
                Log.Erro("O leque de \"o que tem à frente\" não recebeu resposta do jogo.");
                Fala.Pedir("Não deu pra olhar à frente agora. Tente de novo.", PrioridadeDaFala.Critica);
                return;
            }

            Fala.Pedir(DescreverLeque(distancias));
        }

        private static string DescreverLeque(float[] distancias)
        {
            // Frente = o melhor dos dois raios do meio.
            float livre = Math.Max(distancias[3], distancias[4]);
            string texto;
            if (livre >= AlcanceDoLeque - 0.5f)
                texto = "Livre à frente por mais de " + (int)AlcanceDoLeque + " metros";
            else if (livre > 4f)
                texto = "Livre à frente por " + MetrosDoRadar(livre);
            else
                texto = "Bloqueado à frente, " + MetrosDoRadar(livre);

            // Passagem: um raio que vai bem mais longe que um vizinho que bate
            // perto. É o jeito de achar porta, beco ou vão entre dois carros.
            int contadas = 0;
            for (int i = 0; i < distancias.Length && contadas < 2; i++)
            {
                if (i == 3 || i == 4)
                    continue;

                float vizinhoMaisPerto = float.MaxValue;
                if (i > 0)
                    vizinhoMaisPerto = Math.Min(vizinhoMaisPerto, distancias[i - 1]);
                if (i < distancias.Length - 1)
                    vizinhoMaisPerto = Math.Min(vizinhoMaisPerto, distancias[i + 1]);

                if (vizinhoMaisPerto <= 4f && distancias[i] - vizinhoMaisPerto >= 3f)
                {
                    texto += ". Passagem " + DirecaoDoLeque(i) + ", " + MetrosDoRadar(vizinhoMaisPerto);
                    contadas++;
                }
            }

            return texto + ".";
        }

        private static string DirecaoDoLeque(int i)
        {
            double angulo = AnguloDoLeque(i);
            if (angulo <= -60) return "à esquerda";
            if (angulo < -20) return "na diagonal esquerda";
            if (angulo >= 60) return "à direita";
            if (angulo > 20) return "na diagonal direita";
            return "à frente";
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        private static string MetrosDoRadar(float distancia)
        {
            int metros = (int)Math.Round(distancia);
            if (metros < 1)
                return "menos de 1 metro";
            return metros == 1 ? "1 metro" : metros + " metros";
        }

        /// <summary>
        /// Heading do GTA: 0 é norte e cresce no sentido anti-horário (90 = oeste).
        /// </summary>
        private static string PontoCardealDoRadar(float heading)
        {
            string[] nomes = { "norte", "noroeste", "oeste", "sudoeste", "sul", "sudeste", "leste", "nordeste" };
            int indice = (int)Math.Round(((heading % 360f) + 360f) % 360f / 45f) % 8;
            return nomes[indice];
        }

        /// <summary>Tira a altura do vetor (e normaliza, se pedido): o radar olha no plano do chão.</summary>
        private static Vector3 PlanoDoChao(Vector3 v, bool normalizar = true)
        {
            var plano = new Vector3(v.X, v.Y, 0f);
            if (!normalizar)
                return plano;
            float tamanho = plano.Length();
            return tamanho > 0.0001f ? plano / tamanho : new Vector3(0f, 1f, 0f);
        }

        private static float LimitarNoRadar(float valor, float min, float max)
        {
            return valor < min ? min : (valor > max ? max : valor);
        }
    }
}

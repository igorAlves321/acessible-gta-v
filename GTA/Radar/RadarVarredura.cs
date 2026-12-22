using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Varredura do radar: acha a coisa mais perto em cada zona. Pessoas e
    /// veículos vêm da lista do jogo; paredes, postes e cercas vêm das sondas.
    /// </summary>
    public partial class ModPrincipal
    {
        // Sondas de parede: frente, diagonais, lados, baixa e trás.
        private readonly Sonda _sondaFrente = new Sonda();
        private readonly Sonda _sondaDiagonalEsquerda = new Sonda();
        private readonly Sonda _sondaDiagonalDireita = new Sonda();
        private readonly Sonda _sondaLadoEsquerdo = new Sonda();
        private readonly Sonda _sondaLadoDireito = new Sonda();
        private readonly Sonda _sondaBaixa = new Sonda();
        private readonly Sonda _sondaTras = new Sonda();

        /// <summary>Todas as sondas acima, pra zerar e recolher de uma vez.</summary>
        private readonly Sonda[] _sondasDeParede;

        // Metros.
        private const float MeiaLarguraDeUmaPessoa = 0.3f;
        private const float FolgaDoCaminho = 0.3f;

        private bool _andandoDeRe;
        private float _velocidadeDoRadar;
        private float _alcanceDoRadar = 8f;

        private void VarrerRadar(float segundosDesdeAUltima)
        {
            var postura = new PosturaDoRadar(Game.Player.Character);

            if (postura.NoCarro != _radarNoCarro)
            {
                // Trocou entre a pé e carro: leituras antigas não valem mais.
                LimparZonas();
                ZerarSondas();
            }

            _radarNoCarro = postura.NoCarro;
            _velocidadeDoRadar = postura.Velocidade;
            _andandoDeRe = postura.DeRe;
            _alcanceDoRadar = AlcanceDoRadar(postura);

            var achados = new CandidatoDoRadar[_zonas.Length];
            for (int i = 0; i < achados.Length; i++)
                achados[i].Distancia = float.MaxValue;

            ConsiderarPessoas(achados, postura);
            ConsiderarVeiculos(achados, postura);

            if (postura.NoCarro)
                VarrerParedesNoCarro(achados, postura);
            else
                VarrerParedesAPe(achados, postura);

            for (int i = 0; i < _zonas.Length; i++)
                AtualizarZona(_zonas[i], achados[i], segundosDesdeAUltima);
        }

        private Sonda[] SondasDeParede() => new[]
        {
            _sondaFrente, _sondaDiagonalEsquerda, _sondaDiagonalDireita,
            _sondaLadoEsquerdo, _sondaLadoDireito, _sondaBaixa, _sondaTras,
        };

        private void ZerarSondas()
        {
            foreach (Sonda sonda in _sondasDeParede)
                sonda.Zerar();
        }

        /// <summary>
        /// Lê as respostas que chegaram. Tem que rodar todo frame, mesmo sem
        /// varrer: o jogo joga fora a sonda que passa um frame sem ser conferida,
        /// e aí o radar não acharia parede nenhuma.
        /// </summary>
        private void RecolherSondas()
        {
            foreach (Sonda sonda in _sondasDeParede)
                sonda.Recolher();
        }

        /// <summary>No carro, olha mais longe quanto mais rápido. A pé, o valor da configuração.</summary>
        private float AlcanceDoRadar(PosturaDoRadar postura)
        {
            if (postura.NoCarro)
                return Numeros.Limitar(12f + postura.Velocidade * 2.2f, 12f, 80f);

            float alcance = Math.Max(2f, _config.Radar.AlcanceAPe);
            bool correndo = Function.Call<bool>(Hash.IS_PED_SPRINTING, postura.Jogador);
            return correndo ? alcance * 1.25f : alcance;
        }

        // ------------------------------------------------------------------
        // Pessoas e veículos (pela lista do jogo, sem sonda)
        // ------------------------------------------------------------------

        private void ConsiderarPessoas(CandidatoDoRadar[] achados, PosturaDoRadar postura)
        {
            foreach (Ped pessoa in World.GetNearbyPeds(postura.Posicao, _alcanceDoRadar + 3f))
            {
                if (pessoa == null || !pessoa.Exists() || pessoa == postura.Jogador || pessoa.IsDead)
                    continue;
                if (pessoa.IsInVehicle())
                    continue; // quem está dentro de carro já conta como o carro

                ConsiderarEntidade(achados, postura, pessoa, TipoDeObstaculo.Pessoa, "pessoa");
            }
        }

        private void ConsiderarVeiculos(CandidatoDoRadar[] achados, PosturaDoRadar postura)
        {
            foreach (Vehicle veiculo in World.GetNearbyVehicles(postura.Posicao, _alcanceDoRadar + 6f))
            {
                if (veiculo == null || !veiculo.Exists() || (postura.NoCarro && veiculo == postura.Carro))
                    continue;

                // O nome só é pedido ao jogo pro mais perto de cada zona, em NomeDoAchado.
                ConsiderarEntidade(achados, postura, veiculo, TipoDeObstaculo.Veiculo, null);
            }
        }

        private void ConsiderarEntidade(CandidatoDoRadar[] achados, PosturaDoRadar postura,
            Entity entidade, TipoDeObstaculo tipo, string nome)
        {
            Vector3 ate = Geometria.SemAltura(entidade.Position - postura.Posicao);
            float distancia = ate.Length();
            if (distancia < 0.01f)
                return;

            Vector3 rumo = ate / distancia;
            float naFrente = Vector3.Dot(postura.Frente, rumo);
            float naDireita = Vector3.Dot(postura.Direita, rumo);

            if (postura.NoCarro)
            {
                // Tira o pedaço do nosso próprio carro na direção da coisa.
                distancia -= Math.Abs(naFrente) * postura.MeioComprimento + Math.Abs(naDireita) * postura.MeiaLargura;
                distancia = Math.Max(0.1f, distancia);
            }

            if (distancia > _alcanceDoRadar)
                return;

            var candidato = new CandidatoDoRadar
            {
                Tipo = tipo,
                Nome = nome,
                Distancia = distancia,
                Lado = naDireita,
                Entidade = entidade,
            };
            Propor(achados, ZonaDaDirecao(naFrente, naDireita, postura.NoCarro), candidato);

            if (naFrente > 0f && EstaNoCaminho(entidade, Vector3.Dot(ate, postura.Direita), postura))
                Propor(achados, ZonaCaminho, candidato);
        }

        /// <summary>Se o corpo da entidade entra na faixa por onde o jogador vai passar andando reto.</summary>
        /// <param name="desvio">Metros do meio da entidade pra direita (ou esquerda) da linha reta.</param>
        private static bool EstaNoCaminho(Entity entidade, float desvio, PosturaDoRadar postura)
        {
            float meuCorpo = postura.NoCarro ? postura.MeiaLargura : MeiaLarguraDeUmaPessoa;
            float corpoDela = entidade is Vehicle veiculo ? MeiaLarguraVista(veiculo, postura.Direita) : MeiaLarguraDeUmaPessoa;
            return Math.Abs(desvio) <= meuCorpo + corpoDela + FolgaDoCaminho;
        }

        /// <summary>Metade do que o veículo ocupa de lado pra quem olha: atravessado, conta o comprimento.</summary>
        private static float MeiaLarguraVista(Vehicle veiculo, Vector3 direita)
        {
            var (cantoTraseiro, cantoDianteiro) = veiculo.Model.Dimensions;
            Vector3 tamanho = cantoDianteiro - cantoTraseiro;
            Vector3 frenteDele = Geometria.DirecaoNoChao(veiculo.ForwardVector);
            return Math.Abs(Vector3.Dot(frenteDele, direita)) * tamanho.Y / 2f
                + Math.Abs(Vector3.Dot(Geometria.ADireitaDe(frenteDele), direita)) * tamanho.X / 2f;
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

        /// <summary>Fica com o candidato se ele for a coisa mais perto da zona até agora.</summary>
        private static void Propor(CandidatoDoRadar[] achados, int zona, CandidatoDoRadar candidato)
        {
            if (candidato.Distancia < achados[zona].Distancia)
                achados[zona] = candidato;
        }

        // ------------------------------------------------------------------
        // Paredes, postes, cercas (sondas)
        // ------------------------------------------------------------------

        private void VarrerParedesAPe(CandidatoDoRadar[] achados, PosturaDoRadar postura)
        {
            const float raioDoCorpo = 0.35f;
            const IntersectFlags camadas = Sonda.CamadasDeParede;

            Ped eu = postura.Jogador;
            Vector3 frente = postura.Frente;
            Vector3 direita = postura.Direita;
            Vector3 peito = Corpo.Peito(eu);
            Vector3 joelho = Corpo.NaAltura(eu, 0.45f);
            float pes = Corpo.AlturaDosPes(eu);

            float alcance = _alcanceDoRadar;
            float alcanceCurto = Math.Min(alcance, 6f);

            _sondaFrente.Atualizar(peito, frente, alcance, raioDoCorpo, camadas, eu);
            _sondaDiagonalEsquerda.Atualizar(peito, Vector3.Normalize(frente - direita), alcance, raioDoCorpo, camadas, eu);
            _sondaDiagonalDireita.Atualizar(peito, Vector3.Normalize(frente + direita), alcance, raioDoCorpo, camadas, eu);
            _sondaLadoEsquerdo.Atualizar(peito, -direita, alcanceCurto, raioDoCorpo, camadas, eu);
            _sondaLadoDireito.Atualizar(peito, direita, alcanceCurto, raioDoCorpo, camadas, eu);
            _sondaTras.Atualizar(peito, -frente, alcanceCurto, raioDoCorpo, camadas, eu);
            // Sonda fina na altura do joelho: hidrante, frade, mureta. Começa uns
            // 20 cm acima do chão pra meio-fio não contar.
            _sondaBaixa.Atualizar(joelho, frente, alcanceCurto, 0.25f, camadas, eu);

            ProporParede(achados, ZonaFrente, _sondaFrente, "obstáculo", 0f, pes);
            ProporParede(achados, ZonaEsquerda, _sondaDiagonalEsquerda, "obstáculo", -0.7f, pes);
            ProporParede(achados, ZonaDireita, _sondaDiagonalDireita, "obstáculo", 0.7f, pes);
            ProporParede(achados, ZonaEsquerda, _sondaLadoEsquerdo, "parede", -1f, pes);
            ProporParede(achados, ZonaDireita, _sondaLadoDireito, "parede", 1f, pes);
            ProporParede(achados, ZonaAtras, _sondaTras, "parede", 0f, pes);
            ProporParede(achados, ZonaFrente, _sondaBaixa, "obstáculo baixo", 0f, pes, TipoDeObstaculo.Baixo);
            ProporParede(achados, ZonaCaminho, _sondaFrente, "obstáculo", 0f, pes);
            ProporParede(achados, ZonaCaminho, _sondaBaixa, "obstáculo baixo", 0f, pes, TipoDeObstaculo.Baixo);
        }

        private void VarrerParedesNoCarro(CandidatoDoRadar[] achados, PosturaDoRadar postura)
        {
            const IntersectFlags camadas = Sonda.CamadasDeParede;

            Vehicle carro = postura.Carro;
            Vector3 frente = postura.Frente;
            Vector3 direita = postura.Direita;
            float raio = Math.Min(postura.MeiaLargura, 1f);
            float alcance = _alcanceDoRadar;
            float pes = postura.Posicao.Z - Math.Max(0.3f, carro.HeightAboveGround);

            Vector3 paraChoqueDaFrente = postura.Posicao + frente * postura.MeioComprimento;
            Vector3 paraChoqueDeTras = postura.Posicao - frente * postura.MeioComprimento;
            Vector3 ateOFarol = direita * (postura.MeiaLargura * 0.5f);

            // Diagonais a uns 30 graus, mais curtas: pegam a curva e a lateral da pista.
            Vector3 diagonalEsquerda = Vector3.Normalize(frente * 1.7f - direita);
            Vector3 diagonalDireita = Vector3.Normalize(frente * 1.7f + direita);

            _sondaFrente.Atualizar(paraChoqueDaFrente, frente, alcance, raio, camadas, carro);
            _sondaDiagonalEsquerda.Atualizar(paraChoqueDaFrente - ateOFarol, diagonalEsquerda,
                alcance * 0.6f, raio * 0.6f, camadas, carro);
            _sondaDiagonalDireita.Atualizar(paraChoqueDaFrente + ateOFarol, diagonalDireita,
                alcance * 0.6f, raio * 0.6f, camadas, carro);
            _sondaTras.Atualizar(paraChoqueDeTras, -frente, 15f, raio, camadas, carro);

            ProporParede(achados, ZonaFrente, _sondaFrente, "obstáculo", 0f, pes);
            ProporParede(achados, ZonaEsquerda, _sondaDiagonalEsquerda, "obstáculo", -0.7f, pes);
            ProporParede(achados, ZonaDireita, _sondaDiagonalDireita, "obstáculo", 0.7f, pes);
            ProporParede(achados, ZonaAtras, _sondaTras, "obstáculo", 0f, pes);
            ProporParede(achados, ZonaCaminho, _sondaFrente, "obstáculo", 0f, pes);
        }

        private static void ProporParede(CandidatoDoRadar[] achados, int zona, Sonda sonda, string nome,
            float lado, float alturaDosPes, TipoDeObstaculo tipo = TipoDeObstaculo.Parede)
        {
            if (!sonda.BateuEmObstaculo(alturaDosPes))
                return;

            Propor(achados, zona, new CandidatoDoRadar
            {
                Tipo = tipo,
                Nome = nome,
                Distancia = Math.Max(0.1f, sonda.Distancia),
                Lado = lado,
            });
        }

        // ------------------------------------------------------------------
        // Do achado pro estado da zona
        // ------------------------------------------------------------------

        private void AtualizarZona(ZonaDoRadar zona, CandidatoDoRadar achado, float segundos)
        {
            if (achado.Tipo == TipoDeObstaculo.Nada || achado.Distancia > _alcanceDoRadar)
            {
                zona.Limpar();
                return;
            }

            // Velocidade de aproximação pela variação da distância entre varreduras.
            float aproximacao = 0f;
            if (zona.DistanciaAnterior >= 0f && zona.Tipo == achado.Tipo)
                aproximacao = Numeros.Limitar((zona.DistanciaAnterior - achado.Distancia) / segundos, -30f, 30f);
            // Suaviza: uma leitura ruim não pode virar um deslize enorme.
            zona.Aproximacao = zona.Aproximacao * 0.5f + aproximacao * 0.5f;
            zona.DistanciaAnterior = achado.Distancia;

            zona.Movendo = achado.Entidade != null && achado.Entidade.Exists()
                && achado.Entidade.Velocity.Length() > 1f;
            zona.VeiculoAndando = zona.Movendo && achado.Tipo == TipoDeObstaculo.Veiculo;

            zona.NomeDaCoisa = NomeDoAchado(achado);
            zona.Distancia = achado.Distancia;
            zona.DistanciaRelativa = Numeros.Limitar01(achado.Distancia / _alcanceDoRadar);
            zona.Lado = achado.Lado;

            int faixa = FaixaDaDistancia(achado.Distancia, zona.DistanciaRelativa);
            if (faixa != zona.Faixa || achado.Tipo != zona.Tipo)
            {
                // Mudou de faixa ou de tipo: bipa já no próximo tick.
                zona.Faixa = faixa;
                zona.Tipo = achado.Tipo;
                zona.BipesIguais = 0;
                zona.ProximoBipe = 0;
            }
        }

        /// <summary>
        /// O nome de quem ficou com a zona. O de veículo vem do jogo agora, só pro
        /// vencedor: pedir o de todos os carros em volta a cada varredura pesa à toa.
        /// </summary>
        private static string NomeDoAchado(CandidatoDoRadar achado)
        {
            if (achado.Tipo != TipoDeObstaculo.Veiculo)
                return achado.Nome;
            return achado.Entidade is Vehicle veiculo && veiculo.Exists() ? Veiculos.Nome(veiculo) : Texto.De("Veículo");
        }

        private int FaixaDaDistancia(float distancia, float relativa)
        {
            bool encostando = _radarNoCarro
                ? distancia < 1f || (_velocidadeDoRadar > 1f && distancia / _velocidadeDoRadar < 1f)
                : distancia < 0.8f;

            if (encostando)
                return ZonaDoRadar.FaixaEncostando;
            if (relativa > 0.75f)
                return 0;
            if (relativa > 0.5f)
                return 1;
            return relativa > 0.25f ? 2 : 3;
        }
    }
}

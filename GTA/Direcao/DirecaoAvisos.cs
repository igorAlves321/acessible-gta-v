using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Avisos sobre a rua, nos modos Assistivo e Completo: saiu da pista,
    /// contramão, cruzamento chegando e curva forte rápido demais. Cada um tem a
    /// sua opção (fala, tom ou desligado). Nenhum mexe no carro.
    /// </summary>
    public partial class ModPrincipal
    {
        // Tempo que a situação tem que durar pra ser falada.
        private const int TempoForaDaPistaMs = 800;
        private const int TempoDeVoltaAPistaMs = 1500;
        private const int TempoNaContramaoMs = 1500;
        private const int IntervaloDaContramaoMs = 6000;

        /// <summary>Em m/s. Manobrando devagar, esses avisos só atrapalham.</summary>
        private const float VelocidadeMinimaDosAvisos = 3f;

        /// <summary>Metros além da beira que ainda contam como pista (guia, acostamento).</summary>
        private const float FolgaDaBeira = 1.5f;

        /// <summary>Mais longe que isso, dizer de que lado está a pista não ajuda.</summary>
        private const float DistanciaMaximaPraApontarAPista = 60f;

        /// <summary>Quantos metros à esquerda da linha do meio já é contramão.</summary>
        private const float InvasaoDaContramao = 1.2f;

        /// <summary>Perto do cruzamento, virar passa por cima da contramão e é normal.</summary>
        private const float FolgaDoCruzamento = 20f;

        private const float SegundosAteOCruzamento = 5f;
        private const float DistanciaMinimaDoCruzamento = 30f;
        private const float DistanciaMaximaDoCruzamento = 120f;

        /// <summary>Um cruzamento grande tem vários nós: perto assim, é o mesmo.</summary>
        private const float TamanhoDoCruzamento = 45f;

        /// <summary>Freada (m/s²) que a curva pede e já merece aviso.</summary>
        private const float FreadaQueMereceAviso = 2f;
        private const float DistanciaDeCurvaJa = 15f;

        private readonly Persistencia _fora = new Persistencia();
        private readonly Persistencia _naPista = new Persistencia();
        private readonly Persistencia _naContramao = new Persistencia();
        private bool _estavaNaPista;
        private bool _avisouFora;
        private int _proximoAvisoDeContramao;
        private Vector3 _ultimoCruzamento;
        private readonly CurvasAnunciadas _curvasAvisadas = new CurvasAnunciadas();

        /// <summary>
        /// A navegação curva a curva já disse onde virar. Falar do cruzamento por
        /// cima cortaria a instrução.
        /// </summary>
        private bool NavegacaoJaDisseOndeVirar => _avisosDaCurva > 0;

        private void AvisarSobreAVia(Vehicle veiculo, float velocidade)
        {
            bool calado = _config.ModoDoAssistenteDeDirecao == ModoDoAssistente.Desligado
                || _encostando || MenuDePausaAberto || !_temDadosDeRua;
            if (calado)
            {
                ZerarContagensDosAvisos();
                return;
            }

            AvisarSaidaDaPista(veiculo, velocidade);
            if (!_caminho.Confiavel)
            {
                _naContramao.Zerar();
                return;
            }

            AvisarContramao(veiculo.Position, velocidade);
            if (velocidade < VelocidadeMinimaDosAvisos)
                return;

            AvisarCruzamento(veiculo.Position, velocidade);

            // No Completo o mod reduz sozinho e diz "Reduzindo": pedir "reduza" confundiria.
            if (_config.ModoDoAssistenteDeDirecao != ModoDoAssistente.Completo)
                AvisarCurvaForte(velocidade);
        }

        private void AvisarSaidaDaPista(Vehicle veiculo, float velocidade)
        {
            TrechoDePista pista = _caminho.Confiavel
                ? _caminho.Atual
                : LeitorDePista.TrechoMaisPerto(veiculo.Position, veiculo.ForwardVector, false);

            // O jogo às vezes nega asfalto em estrada de terra e túnel, e a conta dos
            // nós às vezes pega a rua vizinha. Só está fora quando os dois concordam.
            bool fora = !LeitorDePista.PontoNaRua(veiculo.Position, veiculo)
                && (pista == null || pista.DistanciaAteAPista(veiculo.Position) > FolgaDaBeira);

            int agora = Game.GameTime;
            if (_fora.Durou(fora, agora, TempoForaDaPistaMs) && _estavaNaPista && velocidade >= VelocidadeMinimaDosAvisos)
            {
                _estavaNaPista = false;
                _avisouFora = true;
                FalarSaidaDaPista(veiculo, pista);
            }

            if (!_naPista.Durou(!fora, agora, TempoDeVoltaAPistaMs))
                return;

            _estavaNaPista = true;
            if (_avisouFora && _config.Direcao.AvisoDeSaidaDaPista == FormaDeAviso.Fala)
                Fala.Pedir(Texto.De("De volta à pista."));
            _avisouFora = false;
        }

        private void FalarSaidaDaPista(Vehicle veiculo, TrechoDePista pista)
        {
            string texto = Texto.De("Fora da pista.");
            float lado = 0f;
            if (pista != null && pista.DistanciaAteAPista(veiculo.Position) < DistanciaMaximaPraApontarAPista)
            {
                float avanco = Numeros.Limitar(pista.Avanco(veiculo.Position), 0f, pista.Comprimento);
                Geometria.LadoDoAlvo(veiculo, pista.Ponto(avanco, 0f), out float frente, out float direita);
                texto += " " + Texto.De("A pista está {0}.", Bussola.LadoRelativo(frente, direita));
                lado = direita;
            }

            Log.Info("Fora da pista. Trecho mais perto: " + (pista == null ? "nenhum" : pista.ToString()));

            // Grave e áspero como cascalho, do lado em que a pista está.
            Avisar(_config.Direcao.AvisoDeSaidaDaPista, texto, new Tom
            {
                Frequencia = 160f,
                FrequenciaFinal = 120f,
                Duracao = 0.4f,
                Lado = lado,
                Onda = FormaDeOnda.DenteDeSerra,
            });
        }

        private void AvisarContramao(Vector3 posicao, float velocidade)
        {
            TrechoDePista pista = _caminho.Atual;
            bool contramao = velocidade >= VelocidadeMinimaDosAvisos && EstaNaContramao(pista, posicao);
            int agora = Game.GameTime;
            if (!_naContramao.Durou(contramao, agora, TempoNaContramaoMs) || agora < _proximoAvisoDeContramao)
                return;

            _proximoAvisoDeContramao = agora + IntervaloDaContramaoMs;
            Log.Info("Contramão. Lateral " + pista.Lateral(posicao).ToString("F1") + " m, trecho de " + pista);
            string texto = pista.MaoDupla
                ? Texto.De("Contramão. Sua faixa está à direita.")
                : Texto.De("Contramão. Esta rua é de mão única pro outro lado.");

            // Desce duas vezes, oco: errado, errado.
            var tom = new Tom
            {
                Frequencia = 500f,
                FrequenciaFinal = 250f,
                Duracao = 0.2f,
                Lado = pista.MaoDupla ? 1f : 0f,
                Onda = FormaDeOnda.Quadrada,
            };
            Avisar(_config.Direcao.AvisoDeContramao, texto, tom, toques: 2);
        }

        private static bool EstaNaContramao(TrechoDePista pista, Vector3 posicao)
        {
            float avanco = pista.Avanco(posicao);
            bool saindoDoCruzamento = pista.NoInicio.HasFlag(PropriedadesDoNo.Cruzamento) && avanco < FolgaDoCruzamento;
            bool entrandoNoCruzamento = pista.NoFim.HasFlag(PropriedadesDoNo.Cruzamento)
                && pista.Comprimento - avanco < FolgaDoCruzamento;
            if (saindoDoCruzamento || entrandoNoCruzamento)
                return false;

            if (!pista.MaoDupla)
                return pista.Sentido == SentidoDaVia.Contra;

            // Estrada de terra é estreita e todo mundo anda no meio.
            return !pista.NoFim.HasFlag(PropriedadesDoNo.ForaDeEstrada)
                && pista.Lateral(posicao) < -(pista.Canteiro / 2f + InvasaoDaContramao);
        }

        private void AvisarCruzamento(Vector3 posicao, float velocidade)
        {
            int indice = ProximoCruzamento();
            if (indice < 0)
                return;

            Vector3 cruzamento = _caminho.Trechos[indice].Fim;
            float distancia = _caminho.DistanciaAteOFimDo(indice, posicao);
            float antecedencia = Numeros.Limitar(velocidade * SegundosAteOCruzamento,
                DistanciaMinimaDoCruzamento, DistanciaMaximaDoCruzamento);
            if (distancia > antecedencia || distancia < 0f
                || Geometria.Distancia2D(cruzamento, _ultimoCruzamento) < TamanhoDoCruzamento)
                return;

            _ultimoCruzamento = cruzamento;
            if (NavegacaoJaDisseOndeVirar && _config.Direcao.AvisoDeCruzamento == FormaDeAviso.Fala)
                return;

            Avisar(_config.Direcao.AvisoDeCruzamento,
                Texto.De("Cruzamento em {0}.", TextoDeDistancia.MetrosRedondos(distancia)),
                new Tom { Frequencia = 880f, Duracao = 0.06f, Onda = FormaDeOnda.Triangulo },
                toques: 2, prioridade: PrioridadeDaFala.Informativa);
        }

        /// <summary>O primeiro trecho que termina num cruzamento, ou -1. Saída de rodovia não conta.</summary>
        private int ProximoCruzamento()
        {
            for (int i = 0; i < _caminho.Trechos.Count; i++)
            {
                PropriedadesDoNo no = _caminho.Trechos[i].NoFim;
                if (no.HasFlag(PropriedadesDoNo.Cruzamento) && !no.HasFlag(PropriedadesDoNo.Rodovia))
                    return i;
            }

            return -1;
        }

        private void AvisarCurvaForte(float velocidade)
        {
            CurvaAFrente curva = _curvas.MaisUrgente(velocidade);
            if (curva == null || curva.FreadaNecessaria(velocidade) < FreadaQueMereceAviso || !_curvasAvisadas.EhNova(curva))
                return;

            LogarCurva("Curva forte", curva, velocidade);

            // Desliza pra cima, do lado pra onde a curva vira.
            Avisar(_config.Direcao.AvisoDeCurvaForte, TextoDaCurvaForte(curva), new Tom
            {
                Frequencia = 400f,
                FrequenciaFinal = 1000f,
                Duracao = 0.35f,
                Lado = Math.Sign(curva.Graus),
                Onda = FormaDeOnda.Triangulo,
            });
        }

        private static string TextoDaCurvaForte(CurvaAFrente curva)
        {
            if (curva.Distancia < DistanciaDeCurvaJa)
            {
                return curva.PraDireita
                    ? Texto.De("Curva forte à direita, reduza já.")
                    : Texto.De("Curva forte à esquerda, reduza já.");
            }

            string distancia = TextoDeDistancia.MetrosRedondos(curva.Distancia);
            return curva.PraDireita
                ? Texto.De("Curva forte à direita em {0}, reduza.", distancia)
                : Texto.De("Curva forte à esquerda em {0}, reduza.", distancia);
        }

        private static void LogarCurva(string oQue, CurvaAFrente curva, float velocidade)
        {
            Log.Info(oQue + ": " + curva.Graus.ToString("F0") + " graus em " + curva.Distancia.ToString("F0")
                + " m, segura a " + curva.VelocidadeSegura.ToString("F1") + " m/s, indo a "
                + velocidade.ToString("F1") + " m/s.");
        }

        /// <summary>Entrega o aviso do jeito que o jogador escolheu. O volume do tom vem da configuração.</summary>
        private void Avisar(FormaDeAviso forma, string texto, Tom tom, int toques = 1,
            PrioridadeDaFala prioridade = PrioridadeDaFala.Critica)
        {
            if (forma == FormaDeAviso.Fala)
                Fala.Pedir(texto, prioridade);
            if (forma != FormaDeAviso.Tom)
                return;

            tom.Volume = _config.VolumeDosTonsDoAssistente;
            for (int i = 0; i < toques; i++)
            {
                Tons.Tocar(tom);
                tom.Atraso += tom.Duracao + 0.06f;
            }
        }

        private void ZerarContagensDosAvisos()
        {
            _fora.Zerar();
            _naPista.Zerar();
            _naContramao.Zerar();
        }

        private void ZerarAvisosDaVia()
        {
            _estavaNaPista = false;
            _avisouFora = false;
            _ultimoCruzamento = Vector3.Zero;
            _curvasAvisadas.Limpar();
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Mira presa em veículo, objeto e ponto marcado. A tecla troca no que a mira
    /// segura (pessoas, veículos ou objetos); com ela presa, puxão pros lados troca a
    /// parte do veículo (motorista, meio, motor, pneus) e puxão pra cima ou pra baixo troca de alvo.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaVarreduraDaMiraMs = 500;
        private const int IntervaloDoEstragoMs = 250;

        // Tempo pra varredura e a busca acharem algo antes de dizer que não há nada.
        private const int EsperaAntesDeDizerQueNaoHaMs = 800;

        // Na mira de pessoas, sem ninguém à vista por esse tempo, vale lembrar que há veículo inimigo.
        private const int EsperaPraLembrarDosVeiculosMs = 1500;
        private const int EntreLembretesDosVeiculosMs = 30000;

        private readonly Intervalo _varreduraDaMira = new Intervalo(IntervaloDaVarreduraDaMiraMs);
        private readonly MiraEmCoisa _miraEmCoisa = new MiraEmCoisa();
        private readonly VigiaDoVeiculoMirado _vigiaDoVeiculoMirado = new VigiaDoVeiculoMirado();
        private readonly Intervalo _leituraDoEstrago = new Intervalo(IntervaloDoEstragoMs);
        private readonly PuxaoDaCamera _puxaoVertical = new PuxaoDaCamera(Control.LookUpDown);
        private List<CoisaNaMira> _coisasDaMira = new List<CoisaNaMira>();
        private int _miraApertadaDesde = -1;
        private bool _disseQueNaoHaAlvo;
        private int _lembrouDosVeiculosEm = -EntreLembretesDosVeiculosMs;
        private int _objetoMirado;
        private bool _objetoJaAcertado;

        private AlvoDaMira AlvoDaMiraAtual => _config.Combate.AlvoDaMira;

        /// <summary>A tecla: pessoas, veículos, objetos, e volta.</summary>
        private void TrocarAlvoDaMira()
        {
            var alvos = (AlvoDaMira[])System.Enum.GetValues(typeof(AlvoDaMira));
            int atual = System.Array.IndexOf(alvos, AlvoDaMiraAtual);
            _config.Combate.AlvoDaMira = alvos[Numeros.AndarEmCirculo(atual, 1, alvos.Length)];
            _config.Salvar();
            SoltarAsMiras();

            string texto = Texto.De("Mira presa em {0}.", AlvosDaMira.Nome(AlvoDaMiraAtual));
            if (!MiraPresaVale)
                texto += " " + Texto.De("A mira presa está desligada no menu Combate.");
            Fala.Pedir(texto);
        }

        private void SoltarAsMiras()
        {
            _miraPresa.Soltar();
            _miraEmCoisa.Soltar();
            _miraApertadaDesde = -1;
            _disseQueNaoHaAlvo = false;
        }

        /// <summary>Marca desde quando o jogador segura a mira, pros avisos de "não há alvo".</summary>
        private int TempoMirando(int agora)
        {
            if (_miraApertadaDesde < 0)
                _miraApertadaDesde = agora;
            return agora - _miraApertadaDesde;
        }

        private void SegurarMiraEmCoisa()
        {
            Ped eu = Game.Player.Character;
            int agora = Game.GameTime;
            if (_varreduraDaMira.Passou(agora))
                _coisasDaMira = ProcurarCoisasDaMira(eu);

            AtualizarMiraEmCoisa(_coisasDaMira);
            if (_miraEmCoisa.Alvo == null)
                DizerSeNaoHaAlvo(agora);
            else
                _disseQueNaoHaAlvo = true;
        }

        /// <summary>Prende, segura e fala do que mudou no alvo, um destes candidatos.</summary>
        private void AtualizarMiraEmCoisa(List<CoisaNaMira> candidatas)
        {
            Ped eu = Game.Player.Character;
            int agora = Game.GameTime;
            switch (_miraEmCoisa.Atualizar(eu, candidatas, agora))
            {
                case MudancaDaMira.Prendeu:
                    _puxaoDaCamera.Desarmar();
                    _puxaoVertical.Desarmar();
                    Fala.Pedir(Texto.De("Mira presa. {0}.", DescreverCoisa(_miraEmCoisa.Alvo)) + ParteSeNaoForAPadrao());
                    break;
                case MudancaDaMira.PerdeuDeVista:
                    Fala.Pedir(Texto.De("Perdi o alvo de vista."));
                    break;
                case MudancaDaMira.NaoEhMaisInimigo:
                    // Objeto sai da lista quando a missão tira o marcador, quase sempre porque ele foi acertado.
                    Fala.Pedir(AlvoDaMiraAtual != AlvoDaMira.Veiculos ? Texto.De("O marcador do alvo sumiu.") : Texto.De("Mira solta."));
                    break;
                case MudancaDaMira.AlvoDestruido:
                    Fala.Pedir(Texto.De("Veículo destruído."), PrioridadeDaFala.Critica);
                    break;
            }

            if (_miraEmCoisa.Alvo == null)
                return;

            if (_leituraDoEstrago.Passou(agora))
                FalarDoEstrago(_miraEmCoisa.Alvo);
            if (_config.Combate.TrocarParteDoCorpo)
                TrocarParteDaCoisa(eu);
            TrocarCoisaDaMira(eu, candidatas, agora);
        }

        /// <summary>"Pneu furado.", "Motorista sem vida.", "Veículo com 50% de saúde.", "Acertou o objeto."</summary>
        private void FalarDoEstrago(CoisaNaMira alvo)
        {
            if (alvo.Entidade is Prop objeto)
            {
                FalarDoAcertoNoObjeto(objeto);
                return;
            }

            Vehicle veiculo = alvo.Veiculo;
            if (veiculo == null || !veiculo.Exists())
                return;

            foreach (AvisoDoVeiculoMirado aviso in _vigiaDoVeiculoMirado.Atualizar(veiculo))
            {
                switch (aviso)
                {
                    case AvisoDoVeiculoMirado.PneuFurado:
                        Fala.Pedir(Texto.De("Pneu furado."));
                        break;
                    case AvisoDoVeiculoMirado.QuemDirigeMorreu:
                        Fala.Pedir(veiculo.IsAircraft ? Texto.De("Piloto sem vida.") : Texto.De("Motorista sem vida."));
                        break;
                    case AvisoDoVeiculoMirado.Dano:
                        string saude = Numeros.Porcentagem(VigiaDoVeiculoMirado.Saude(veiculo), 1f);
                        Fala.Pedir(Texto.De("Veículo com {0} de saúde.", saude));
                        break;
                }
            }
        }

        /// <summary>
        /// "Acertou o objeto." no primeiro tiro que pega nele. O jogo guarda o dano pra
        /// missão, e o mod não apaga: só começa a contar do que já estava quando a mira pegou.
        /// </summary>
        private void FalarDoAcertoNoObjeto(Prop objeto)
        {
            if (!objeto.Exists())
                return;

            bool acertado = objeto.HasBeenDamagedBy(Game.Player.Character);
            if (objeto.Handle != _objetoMirado)
            {
                _objetoMirado = objeto.Handle;
                _objetoJaAcertado = acertado;
                return;
            }

            if (acertado && !_objetoJaAcertado)
                Fala.Pedir(Texto.De("Acertou o objeto."));
            _objetoJaAcertado = acertado;
        }

        private List<CoisaNaMira> ProcurarCoisasDaMira(Ped eu)
        {
            if (AlvoDaMiraAtual == AlvoDaMira.Objetos)
                return DetectorDeObjetosDaMira.Procurar(eu, RaioDosObjetosDaMira);

            return DetectorDeVeiculosInimigos.Procurar(eu, RaioDosVeiculosDaMira, Segurancas.EhSeguranca)
                .Select(CoisaNaMira.DeVeiculo)
                .ToList();
        }

        private float RaioDosObjetosDaMira => System.Math.Max(RaioMinimoDosInimigos, _config.Combate.RaioDosObjetosNaMira);

        private float RaioDosVeiculosDaMira => System.Math.Max(RaioMinimoDosInimigos, _config.Combate.RaioDosVeiculosNaMira);

        /// <summary>Uma vez por mirada: sem isso, a mira apertada sem efeito parece defeito.</summary>
        private void DizerSeNaoHaAlvo(int agora)
        {
            if (_disseQueNaoHaAlvo || TempoMirando(agora) < EsperaAntesDeDizerQueNaoHaMs)
                return;

            _disseQueNaoHaAlvo = true;
            Fala.Pedir(AlvoDaMiraAtual == AlvoDaMira.Objetos
                ? Texto.De("Nenhum objeto marcado à vista.")
                : Texto.De("Nenhum veículo inimigo à vista."));
        }

        /// <summary>Na mira de pessoas, sem ninguém à vista, avisa se há veículo inimigo, como o helicóptero da polícia.</summary>
        private void LembrarDosVeiculos(int agora)
        {
            if (_miraPresa.Alvo != null || TempoMirando(agora) < EsperaPraLembrarDosVeiculosMs
                || agora - _lembrouDosVeiculosEm < EntreLembretesDosVeiculosMs)
                return;

            _lembrouDosVeiculosEm = agora;
            int quantos = DetectorDeVeiculosInimigos.Procurar(Game.Player.Character, RaioDosVeiculosDaMira, Segurancas.EhSeguranca).Count;
            if (quantos == 0)
                return;

            string veiculos = quantos == 1 ? Texto.De("1 veículo inimigo") : Texto.De("{0} veículos inimigos", quantos);
            Fala.Pedir(Texto.De("Nenhuma pessoa à vista, mas tem {0}. Troque o alvo da mira pra veículos.", veiculos));
        }

        /// <summary>Puxão pra esquerda sobe pelas partes do alvo, pra direita desce.</summary>
        private void TrocarParteDaCoisa(Ped eu)
        {
            int sentido = _puxaoDaCamera.Ler(Game.GameTime);
            if (sentido == 0)
                return;

            string texto;
            switch (_miraEmCoisa.TrocarParte(sentido, eu))
            {
                case TrocaDaParte.Trocou:
                    SonsDoCombate.ParteDoCorpo(_miraEmCoisa.ParteEscolhida.Altura, Numeros.Limitar01(_config.Combate.Volume));
                    texto = DescreverParteDaCoisa();
                    break;
                case TrocaDaParte.SoUmaParte:
                    texto = Texto.De("Este alvo só tem uma parte pra mirar agora.");
                    break;
                default:
                    texto = Texto.De("Essa parte não aparece agora. A parte não mudou.");
                    break;
            }

            Fala.ResponderTecla(() => Fala.Pedir(texto));
        }

        /// <summary>Puxão pra cima vai pro próximo alvo, pra baixo volta, pela distância.</summary>
        private void TrocarCoisaDaMira(Ped eu, List<CoisaNaMira> candidatas, int agora)
        {
            // O eixo do jogo cresce pra baixo: pra cima é negativo.
            int sentido = -_puxaoVertical.Ler(agora);
            if (sentido == 0)
                return;

            string texto = _miraEmCoisa.TrocarAlvo(sentido, eu, candidatas, agora)
                ? DescreverCoisa(_miraEmCoisa.Alvo) + "." + ParteSeNaoForAPadrao()
                : Texto.De("Não tem outro alvo à vista.");
            Fala.ResponderTecla(() => Fala.Pedir(texto));
        }

        /// <summary>"Buzzard, 80 metros".</summary>
        private static string DescreverCoisa(CoisaNaMira coisa)
        {
            float distancia = Game.Player.Character.Position.DistanceTo(coisa.Centro);
            return coisa.Nome + ", " + TextoDeDistancia.Metros(distancia);
        }

        /// <summary>Mirando no meio, como sempre, a parte não precisa ser dita.</summary>
        private string ParteSeNaoForAPadrao()
        {
            CoisaNaMira alvo = _miraEmCoisa.Alvo;
            bool noPadrao = !_miraEmCoisa.EscolhidaEscondida && _miraEmCoisa.ParteMirada?.Chave == alvo.ChaveDaPartePadrao;
            return noPadrao ? "" : " " + DescreverParteDaCoisa();
        }

        /// <summary>"Pneus." ou, com eles escondidos, "Pneus, não aparecem agora. Mirando: meio do veículo."</summary>
        private string DescreverParteDaCoisa()
        {
            CoisaNaMira coisa = _miraEmCoisa.Alvo;
            ParteDaCoisa mirada = _miraEmCoisa.ParteMirada;
            ParteDaCoisa escolhida = _miraEmCoisa.ParteEscolhida;
            if (!_miraEmCoisa.EscolhidaEscondida || escolhida == null)
                return Texto.De("Mirando: {0}.", mirada.Nome(coisa));

            return Texto.De("{0}, fora de vista.", escolhida.Nome(coisa)) + " "
                + Texto.De("Mirando: {0}.", mirada.Nome(coisa));
        }
    }
}

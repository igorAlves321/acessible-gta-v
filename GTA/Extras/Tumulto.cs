using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// As pessoas da rua brigam entre si, em fases que sobem com o tempo. Aqui
    /// ficam o começo, o fim, as fases e o que é falado. O jogador nunca é alvo.
    /// As outras partes:
    /// - BrigasDeRua, Briga e EscolhaDeBrigoes: as brigas e quem entra nelas.
    /// - OpcoesDoTumulto: quem briga, a intensidade e o que a polícia faz.
    /// - PoliciaDoTumulto, ChamadaDaPolicia e PrisaoDeBrigao: a polícia do tumulto.
    /// - TirosNoTumulto: de onde vêm os tiros, e quem sacou arma perto.
    /// - BoletimDoTumulto: o resumo falado quando a situação muda.
    /// - AlarmesDoTumulto: alarmes de carro disparando por perto.
    /// - GuardaDoTumulto: quando ele se desliga sozinho pra proteger o jogador.
    /// </summary>
    public sealed class Tumulto
    {
        private const int IntervaloDaGuardaMs = 200;
        private const int IntervaloDasBrigasMs = 2000;
        private const int IntervaloDosXingamentosMs = 2500;
        private const int IntervaloEntreAvisosDeBrigaMs = 8000;

        /// <summary>Esse tempo sem briga nenhuma merece explicação, e de novo a cada tanto.</summary>
        private const int SemBrigaAteAvisarMs = 25000;

        private const float BrigaPertoDoJogador = 10f;
        private const float AlcanceDosXingamentos = 25f;

        /// <summary>Na intensidade empenhada cabem mais brigas em cada fase, em porcentagem.</summary>
        private const int BrigasNaEmpenhadaPorcento = 150;

        // Falas que o próprio jogo tem, na voz de cada pessoa.
        private static readonly string[] Xingamentos = { "GENERIC_INSULT_MED", "GENERIC_INSULT_HIGH" };

        private readonly Func<Ped, string> _descrever;
        private readonly BrigasDeRua _brigas = new BrigasDeRua();
        private readonly Interrupcao _interrupcao = new Interrupcao();
        private readonly Intervalo _guarda = new Intervalo(IntervaloDaGuardaMs);
        private readonly Intervalo _manutencao = new Intervalo(IntervaloDasBrigasMs);
        private readonly Intervalo _xingamento = new Intervalo(IntervaloDosXingamentosMs);
        private readonly Intervalo _avisoDeBriga = new Intervalo(IntervaloEntreAvisosDeBrigaMs);
        private readonly Persistencia _semBriga = new Persistencia();
        private readonly Random _sorte = new Random();
        private readonly TirosNoTumulto _tiros;
        private readonly PoliciaDoTumulto _policia;
        private readonly GuardaDoTumulto _protecao = new GuardaDoTumulto();
        private readonly BoletimDoTumulto _boletim = new BoletimDoTumulto();
        private readonly AlarmesDoTumulto _alarmes = new AlarmesDoTumulto();

        private bool _ativo;
        private int _comecouEm;
        private int _fase;
        private int _faseAnunciada;
        private bool _falouBrigaDaFase;
        private bool _procurado;

        /// <param name="descrever">Quem é a pessoa e onde está ("Homem, 8 metros, à direita").</param>
        public Tumulto(Func<Ped, string> descrever)
        {
            _descrever = descrever;
            _tiros = new TirosNoTumulto(descrever);
            _policia = new PoliciaDoTumulto(descrever);
        }

        private static Ped Eu => Game.Player.Character;

        private static ConfiguracaoDosExtras Opcoes => Configuracao.Atual.Extras;

        public bool Ativo => _ativo;

        private FaseDoTumulto Fase => FaseDoTumulto.Todas[_fase];

        public void Comecar()
        {
            string impedimento = MotivoPraNaoComecar();
            if (impedimento != null)
            {
                Fala.Pedir(impedimento);
                return;
            }

            _fase = 0;
            _faseAnunciada = 0;
            _falouBrigaDaFase = false;
            _procurado = false;
            _semBriga.Zerar();
            _boletim.Zerar();
            _comecouEm = Game.GameTime;
            _interrupcao.Comecar();
            _protecao.Comecar(Eu);
            _brigas.Comecar(Eu);
            _ativo = true;
            ManterBrigas(Game.GameTime);

            string gente = _brigas.Disponiveis.Count == 0 ? " " + Texto.De("Ninguém por perto ainda.") : "";
            Fala.Pedir(Texto.De("Tumulto começou, {0}.", DescreverFase()) + gente);
        }

        public void Parar()
        {
            if (!_ativo)
            {
                Fala.Pedir(Texto.De("Não tem tumulto agora."));
                return;
            }

            Desfazer();
            Fala.Pedir(Texto.De("Tumulto parado."));
        }

        /// <summary>Chamado a cada tick.</summary>
        /// <param name="calado">Não anuncia o andamento agora; o perigo pro jogador ainda é falado.</param>
        public void Tick(bool calado)
        {
            if (!_ativo || Game.IsPaused)
                return;

            int inicio = Relogio.Agora;
            TickAtivo(calado);

            string travando = _ativo ? _protecao.AnotarFrame(Relogio.Agora - inicio, Game.GameTime) : null;
            if (travando != null)
                Desligar(travando);
        }

        private void TickAtivo(bool calado)
        {
            int agora = Game.GameTime;
            if (_guarda.Passou(agora))
            {
                if (!ContinuaSeguro())
                    return;
                AfastarDaPoliciaSeProcurado();
            }

            if (_manutencao.Passou(agora))
            {
                SubirDeFase(agora);
                ManterBrigas(agora);
                if (!calado && Opcoes.ComentarioDoTumulto != ComentarioDoTumulto.Desligado)
                    Narrar(agora);
            }

            if (_xingamento.Passou(agora))
                AlguemXinga();

            // Desligar a opção no meio do tumulto cala na hora o que já está tocando.
            if (Opcoes.AlarmesNoTumulto)
                _alarmes.Tick(Eu, _fase, agora);
            else
                _alarmes.Desfazer();

            _policia.Tick(Eu, _brigas, _fase, Opcoes.PoliciaNoTumulto, _procurado, calado,
                Opcoes.ComentarioDoTumulto == ComentarioDoTumulto.Desligado, agora);

            // Mesmo calado: tiro por perto é perigo. Os estalos são som de combate, no volume dele.
            bool policiaDoTumulto = Opcoes.PoliciaNoTumulto != PoliciaNoTumulto.Nenhuma && !_procurado;
            _tiros.Tick(Eu, Numeros.Limitar01(Configuracao.Atual.Combate.Volume), policiaDoTumulto, agora);
        }

        /// <summary>Para sem falar e devolve todo mundo ao que era.</summary>
        public void Desfazer()
        {
            _ativo = false;

            // O erro de uma parte não pode deixar as outras como o tumulto deixou.
            Limpeza.Tentar("a polícia do tumulto", _policia.Desfazer);
            Limpeza.Tentar("as brigas do tumulto", _brigas.Desfazer);
            Limpeza.Tentar("o aviso de tiros do tumulto", _tiros.Zerar);
            Limpeza.Tentar("os alarmes de carro do tumulto", _alarmes.Desfazer);
            _boletim.Zerar();
        }

        /// <summary>
        /// "fase 2 de 4, primeiras brigas, 4 pessoas brigando, próxima fase em cerca
        /// de 40 segundos, polícia a caminho", ou "parado".
        /// </summary>
        public string Situacao()
        {
            if (!_ativo)
                return Texto.De("parado");

            // Cada briga tem duas pessoas.
            int brigando = _brigas.Acontecendo.Count() * 2;
            return DescreverFase() + ", " + (brigando == 0
                ? Texto.De("ninguém brigando")
                : Texto.De("{0} pessoas brigando", brigando))
                + ", " + ProximaFase()
                + ", " + _policia.Situacao(Opcoes.PoliciaNoTumulto, _procurado);
        }

        /// <summary>Dito depois de mudar uma escolha do tumulto: quem já briga continua como estava.</summary>
        public string LembreteDeEscolha()
        {
            return _ativo ? Texto.De("Vale pras brigas que começarem daqui pra frente.") : null;
        }

        public string BrigaMaisPerto()
        {
            Ped pessoa = MaisPerto(_brigas.Acontecendo);
            return pessoa == null ? Texto.De("nenhuma") : _descrever(pessoa);
        }

        /// <summary>Quanto falta pra fase seguinte, contado a partir do começo do tumulto.</summary>
        private string ProximaFase()
        {
            if (_fase + 1 >= FaseDoTumulto.Todas.Length)
                return Texto.De("última fase");

            int faltaMs = Math.Max(0, FaseDoTumulto.Todas[_fase + 1].ComecaEmMs - (Game.GameTime - _comecouEm));
            return Texto.De("próxima fase em {0}", TextoDeTempo.Aproximado(faltaMs / 1000f));
        }

        private string DescreverFase()
        {
            return Texto.De("fase {0} de {1}, {2}", _fase + 1, FaseDoTumulto.Todas.Length, Fase.Nome);
        }

        private void ManterBrigas(int agora)
        {
            QuemBriga quem = _procurado ? OpcoesDoTumulto.SemPolicia(Opcoes.QuemBrigaNoTumulto) : Opcoes.QuemBrigaNoTumulto;
            _brigas.Manter(Eu, quem, Opcoes.IntensidadeDoTumulto, MaximoDeBrigas(), agora);
        }

        /// <summary>
        /// Com estrela, a polícia vem atrás do jogador: ninguém do tumulto fica
        /// brigando com ela no caminho, e a polícia do tumulto é cancelada.
        /// </summary>
        private void AfastarDaPoliciaSeProcurado()
        {
            bool procurado = Game.Player.WantedLevel > 0;
            if (procurado)
                _brigas.SoltarPolicia();

            if (procurado == _procurado)
                return;

            _procurado = procurado;

            // Sem polícia no tumulto, a multidão não tinha do que recuar: a fala só confundiria.
            if (!PoliciaTemPapel())
                return;

            if (procurado)
                Fala.Pedir(Texto.De("Você está procurado: a multidão recuou da polícia."), PrioridadeDaFala.Critica);
            else
                Fala.Pedir(Texto.De("Sem estrelas: a polícia volta pro tumulto."));
        }

        private static bool PoliciaTemPapel()
        {
            return Opcoes.PoliciaNoTumulto != PoliciaNoTumulto.Nenhuma
                || OpcoesDoTumulto.AceitaPolicia(Opcoes.QuemBrigaNoTumulto);
        }

        private int MaximoDeBrigas()
        {
            int maximo = Fase.MaximoDeBrigas;
            return Opcoes.IntensidadeDoTumulto == IntensidadeDoTumulto.Empenhada
                ? maximo * BrigasNaEmpenhadaPorcento / 100
                : maximo;
        }

        private string MotivoPraNaoComecar()
        {
            if (_ativo)
                return Texto.De("O tumulto já está acontecendo: {0}.", Situacao());
            if (Game.IsMissionActive)
                return Texto.De("Agora não dá, você está numa missão.");
            return MomentoDoJogo.MotivoPraNaoAgir();
        }

        /// <summary>Para se algo interrompeu o jogo livre ou se a proteção mandar, e tira da briga quem atacar o jogador.</summary>
        private bool ContinuaSeguro()
        {
            string motivo = _interrupcao.Motivo();
            if (motivo != null)
            {
                Desfazer();
                Fala.Pedir(Texto.De("O tumulto parou: {0}.", motivo));
                return false;
            }

            string perigo = TirarAgressor() ?? _protecao.ConferirVida(Eu);
            if (perigo == null)
                return true;

            Desligar(perigo);
            return false;
        }

        /// <summary>Tira da briga quem atacar o jogador. Devolve o motivo pra desligar, se já foram ataques demais.</summary>
        private string TirarAgressor()
        {
            Ped agressor = _brigas.QuemAtaca(Eu);
            if (agressor == null)
                return null;

            string quem = _descrever(agressor);
            _brigas.Expulsar(agressor, Eu);
            Fala.Pedir(Texto.De("Alguém do tumulto virou contra você: {0}. Tirei da briga.", quem),
                PrioridadeDaFala.Critica);
            return _protecao.AnotarAtaque(Game.GameTime);
        }

        /// <summary>A proteção mandou parar: desfaz tudo e diz por quê.</summary>
        private void Desligar(string motivo)
        {
            Desfazer();
            Log.Info("Tumulto desligado pela proteção: " + motivo + ".");
            Fala.Pedir(Texto.De("O tumulto se desligou: {0}.", motivo), PrioridadeDaFala.Critica);
        }

        private void Narrar(int agora)
        {
            AnunciarFase();
            AvisarBrigas(agora);
            AvisarFaltaDeBrigas(agora);
            DarBoletim(agora);
        }

        /// <summary>Comentário de fundo: só com o leitor quieto, e só se algum número mudou.</summary>
        private void DarBoletim(int agora)
        {
            if (Fala.Ocupada)
                return;

            ComentarioDoTumulto nivel = Opcoes.ComentarioDoTumulto;
            NumerosDoTumulto numeros = NumerosDeAgora();
            if (!_boletim.Merece(numeros, nivel, agora))
                return;

            string brigaMaisPerto = nivel == ComentarioDoTumulto.Detalhado ? BrigaMaisPerto() : null;
            Fala.Pedir(BoletimDoTumulto.Montar(numeros, nivel, brigaMaisPerto), PrioridadeDaFala.Ambiente,
                () => _boletim.Lembrar(numeros, agora));
        }

        private NumerosDoTumulto NumerosDeAgora()
        {
            List<Briga> acontecendo = _brigas.Acontecendo.ToList();
            Ped maisPerto = MaisPerto(acontecendo);
            return new NumerosDoTumulto
            {
                Brigas = acontecendo.Count,
                Caidos = _brigas.Caidos,
                Armados = _tiros.QuantosArmados,
                BrigaMaisPerto = maisPerto == null ? -1f : Distancia(maisPerto),
            };
        }

        /// <summary>Sobe mesmo calado, pra a situação e o número de brigas não ficarem pra trás.</summary>
        private void SubirDeFase(int agora)
        {
            int nova = FaseDoTumulto.IndiceEm(agora - _comecouEm);
            if (nova == _fase)
                return;

            _fase = nova;
            _falouBrigaDaFase = false;
            _semBriga.Zerar();
        }

        /// <summary>A fase que subiu com o menu de pausa aberto é dita assim que ele fecha.</summary>
        private void AnunciarFase()
        {
            if (_faseAnunciada == _fase)
                return;

            _faseAnunciada = _fase;
            Fala.Pedir(Texto.De("Tumulto, {0}.", DescreverFase()));
        }

        /// <summary>Fala a primeira briga de cada fase e as que começam perto do jogador.</summary>
        private void AvisarBrigas(int agora)
        {
            Briga nova = _brigas.Acontecendo.FirstOrDefault(b => !b.Avisada && MereceAviso(b));
            if (nova == null || !_avisoDeBriga.Passou(agora))
                return;

            nova.Avisada = true;
            _falouBrigaDaFase = true;
            Fala.Pedir(Texto.De("Briga: {0}.", _descrever(MaisPerto(new[] { nova }))));
        }

        private bool MereceAviso(Briga briga)
        {
            return !_falouBrigaDaFase || Distancia(briga.Um) <= BrigaPertoDoJogador;
        }

        /// <summary>Tumulto sem briga parece defeito: diz o porquê.</summary>
        private void AvisarFaltaDeBrigas(int agora)
        {
            bool faltando = Fase.MaximoDeBrigas > 0 && !_brigas.Acontecendo.Any();
            if (!_semBriga.Durou(faltando, agora, SemBrigaAteAvisarMs))
                return;

            _semBriga.Zerar();
            Fala.Pedir(_brigas.Disponiveis.Count < 2
                ? Texto.De("Tumulto sem brigas: pouca gente na rua aqui.")
                : Texto.De("Tumulto sem brigas: as pessoas por perto não estão brigando."));
        }

        /// <summary>O barulho do tumulto vem da voz das pessoas. Espera o leitor de tela acabar.</summary>
        private void AlguemXinga()
        {
            if (Fala.Ocupada)
                return;

            // IsDead também é true pra quem já sumiu do mundo.
            List<Ped> perto = _brigas.Disponiveis.FindAll(p => !p.IsDead && Distancia(p) <= AlcanceDosXingamentos);
            if (perto.Count == 0)
                return;

            perto[_sorte.Next(perto.Count)].PlayAmbientSpeech(
                Xingamentos[_sorte.Next(Xingamentos.Length)], SpeechModifier.ForceShouted);
        }

        private static Ped MaisPerto(IEnumerable<Briga> brigas)
        {
            return brigas.SelectMany(b => new[] { b.Um, b.Outro }).OrderBy(Distancia).FirstOrDefault();
        }

        private static float Distancia(Ped pessoa) => pessoa.Position.DistanceTo(Eu.Position);
    }
}

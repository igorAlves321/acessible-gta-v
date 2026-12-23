using System;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Piloto automático: o próprio jogo leva o jogador até o waypoint do mapa. Aqui
    /// fica o que é igual em todo jeito de ir: ligar, desligar, trocar de destino e
    /// devolver o controle. Cada jeito (carro, a pé, helicóptero...) tem a sua classe,
    /// e a situação do jogador escolhe qual.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Se o waypoint mudar mais que isso, o piloto troca de destino.</summary>
        private const float MudancaDeWaypoint = 30f;

        /// <summary>No ar, o segundo aperto da tecla vale até esse tempo depois do primeiro.</summary>
        private const int TempoPraConfirmarMs = 6000;

        private readonly JeitoDeIr[] _jeitosDeIr;

        private JeitoDeIr[] CriarJeitosDeIr() => new JeitoDeIr[]
        {
            // Vem antes de todos: com a polícia atrás, primeiro é despistar.
            new PilotoDeFuga(DeveFugirDaPolicia),
            // Vem antes do carro comum: com um alvo andando, ir pro waypoint é ir pra onde ele já não está.
            new PilotoDePerseguicao(CarroDoMarcadorSeguido, MissaoEhCorrida, DeveDerrubar, EhPraPegar),
            new PilotoDeCarro(() => SeguindoMarcador() ? _marcadorSeguido : null),
            // Vem antes do piloto a pé comum: quem anda não está mais onde estava.
            new PilotoAcompanhaPessoa(PessoaPraAcompanhar, CriarCombateDoPiloto(), MissaoTemPressa),
            new PilotoAPe(DestinoEhExato, CriarCombateDoPiloto(), MissaoTemPressa,
                new ColetaNoCaminho(() => _config.Direcao.PilotoPegaItens)),
            new PilotoDeHelicoptero(),
            new PilotoDeAviao(_pistas, soPousar: false),
            new PilotoDeBarco(),
        };

        private readonly Intervalo _checagemDoPiloto = new Intervalo(500);
        private JeitoDeIr _jeitoDoPiloto;
        private Vector3? _pilotoDestino;
        private Blip _marcadorAoLigar;
        private int _confirmarDesligarAte;
        private readonly FiltroDeRepeticao _repeticaoDoPiloto = new FiltroDeRepeticao();

        /// <summary>O mod está levando o jogador. Outros recursos consultam pra não atrapalhar.</summary>
        private bool _pilotoLigado => _jeitoDoPiloto != null;

        /// <summary>NumPad asterisco: liga ou desliga o piloto automático.</summary>
        private void AlternarPilotoAutomatico()
        {
            // Segurada, a tecla confirmaria sozinha o segundo aperto que solta o controle no ar.
            if (_repeticaoDoPiloto.EhRepeticao(Relogio.Agora))
                return;

            if (_pilotoLigado)
                PedirPraDesligarPiloto();
            else if (_seguirDepoisDaProtecao || _seguraPosicao)
                SoltarPilotoNaProtecao();
            else
            {
                if (ObjetivoEhMirar())
                {
                    if (_config.Combate.MirarNoPiloto)
                    {
                        AlternarMiraDoPiloto();
                        return;
                    }

                    Fala.Pedir(Texto.De("O objetivo agora é mirar, não andar. {0}", _textoDoObjetivo));
                    return;
                }

                if (_missaoPedeProtecao && PertoDoPontoDeProtecao())
                {
                    Encostar();
                    return;
                }

                SeguirObjetivoSePreciso();
                LigarPiloto();
                // Apertar com o jogo no controle não liga nada, mas também não é desistir: continua quando ele soltar.
                bool jaEsperava = _pilotoEsperaObjetivo && MomentoDoJogo.JogoNoControle;
                _pilotoEsperaObjetivo = (_pilotoLigado || _descendoDoCarro || jaEsperava) && Game.IsMissionActive;
            }
        }

        private void LigarPiloto()
        {
            Ped jogador = Game.Player.Character;
            Vehicle veiculo = jogador.IsInVehicle() ? jogador.CurrentVehicle : null;
            if (veiculo != null && veiculo.Driver != jogador)
            {
                Fala.Pedir(Texto.De("Sente no banco do motorista pra usar o piloto automático."));
                return;
            }

            if (veiculo == null ? PegarVeiculo(jogador) : DescerPraAcompanhar(veiculo))
                return;

            Decisao decisao = DecidirAgora();
            if (decisao.Modo == ModoDoPiloto.SemObjetivo)
            {
                PlanoBDoPiloto(decisao);
                return;
            }

            JeitoDeIr jeito = EscolherJeito(decisao.Modo, veiculo);
            if (jeito == null)
            {
                Fala.Pedir(Texto.De("O piloto automático não funciona neste veículo."));
                return;
            }

            LigarPilotoCom(jeito, jogador, veiculo);
        }

        /// <summary>
        /// Dá a direção ao jeito escolhido, se ele aceitar. Se outro jeito estava
        /// ligado, este toma o lugar dele; se recusar, o de antes continua.
        /// </summary>
        /// <param name="lugar">Pra onde ir quando não é o destino do mapa.</param>
        private void LigarPilotoCom(JeitoDeIr jeito, Ped jogador, Vehicle veiculo, Vector3? lugar = null)
        {
            Vector3? destino = lugar ?? LerDestino();
            jeito.Preparar(jogador, veiculo);
            string recusa = MotivoDoJogo(jogador) != null
                ? Texto.De("Agora não dá pra ligar o piloto automático.")
                : MotivoDoVooDoMenu(veiculo) ?? jeito.RecusaParaLigar() ?? jeito.RecusaDoDestino(destino);
            if (recusa != null)
            {
                Fala.Pedir(recusa);
                return;
            }

            // A tarefa nova toma o lugar da antiga; só o que o jeito antigo mudou além dela precisa ser desfeito.
            _jeitoDoPiloto?.Encerrar();
            _jeitoDoPiloto = jeito;
            _pilotoDestino = destino;
            _marcadorAoLigar = _marcadorSeguido;
            _confirmarDesligarAte = 0;
            _checagemDoPiloto.Reiniciar(Game.GameTime);
            jeito.Partir(destino);

            Log.Info(jeito.GetType().Name + " ligado. Destino: " + (destino?.ToString() ?? "nenhum"));
            DiarioDoPiloto.Anotar("quem faz: " + jeito.GetType().Name);
        }

        /// <summary>No chão desliga na hora. No ar, avisa antes e espera o segundo aperto.</summary>
        private void PedirPraDesligarPiloto()
        {
            if (_jeitoDoPiloto.EstaNoAr && Game.GameTime > _confirmarDesligarAte)
            {
                _confirmarDesligarAte = Game.GameTime + TempoPraConfirmarMs;
                Fala.Pedir(Texto.De("Você está no ar. Aperte de novo pra assumir o controle."), PrioridadeDaFala.Critica);
                return;
            }

            _pilotoEsperaObjetivo = false;
            _protegerAoChegar = false;
            _seguirDepoisDaProtecao = false;
            _seguraPosicao = false;
            DesligarPiloto(new FimDoPiloto(Texto.De("Piloto automático desligado. Você está no controle."),
                PrioridadeDaFala.Informativa), false);
        }

        // As setas também mexem no celular do jogo: fora do piloto, o mod fica quieto.

        /// <summary>Seta direita: mais rápido. Só faz algo com o piloto ligado.</summary>
        private void AumentarVelocidadeDoPiloto() => MudarVelocidadeDoPiloto(1);

        /// <summary>Seta esquerda: mais devagar. Só faz algo com o piloto ligado.</summary>
        private void DiminuirVelocidadeDoPiloto() => MudarVelocidadeDoPiloto(-1);

        /// <summary>Seta pra cima: mais alto. Só faz algo com o piloto de helicóptero ou avião.</summary>
        private void AumentarAltitudeDoPiloto() => MudarAltitudeDoPiloto(1);

        /// <summary>Seta pra baixo: mais baixo. Só faz algo com o piloto de helicóptero ou avião.</summary>
        private void DiminuirAltitudeDoPiloto() => MudarAltitudeDoPiloto(-1);

        private void MudarVelocidadeDoPiloto(int sentido)
        {
            if (_pilotoLigado && !CelularNaMao())
                _jeitoDoPiloto.MudarVelocidade(sentido);
        }

        private void MudarAltitudeDoPiloto(int sentido)
        {
            if (_pilotoLigado && _jeitoDoPiloto.TemAltitude && !CelularNaMao())
                _jeitoDoPiloto.MudarAltitude(sentido);
        }

        /// <summary>Chamado a cada tick.</summary>
        private void TickPilotoAutomatico()
        {
            if (!_pilotoLigado || Game.IsPaused)
                return;

            try
            {
                SegurarCelularNoVoo();

                FimDoPiloto fim = _jeitoDoPiloto.ConferirTodoFrame();
                if (fim != null)
                {
                    // Só a tecla do jogador para o piloto aqui: ele quis assumir o controle.
                    _pilotoEsperaObjetivo = false;
                    _seguirDepoisDaProtecao = false;
                    _seguraPosicao = false;
                    DesligarPiloto(fim, false);
                }
                else if (_checagemDoPiloto.Passou(Game.GameTime))
                    ConferirPiloto();
            }
            catch (Exception ex)
            {
                Log.Erro("Erro no piloto automático.", ex);
                if (_pilotoLigado)
                    DesligarPiloto(new FimDoPiloto(Texto.De("Erro no piloto automático. Você está no controle.")), false);
            }
        }

        private void ConferirPiloto()
        {
            string motivo = _jeitoDoPiloto.MotivoPraParar() ?? MotivoDoJogo(_jeitoDoPiloto.Jogador);
            if (motivo != null)
            {
                _pilotoEsperaObjetivo &= !_jeitoDoPiloto.Jogador.IsDead;
                DesligarPiloto(new FimDoPiloto(Texto.De("Piloto automático desligado.") + " " + motivo, PrioridadeDaFala.Informativa), true);
                return;
            }

            if (TrocouAViagemPelaFuga() || TrocouPraPerseguirDeCarro() || MudouODestino())
                return;

            FimDoPiloto fim = _jeitoDoPiloto.Conferir();
            if (fim == null)
                return;

            if (VaiPegarOVeiculoDoObjetivo(fim))
                return;

            bool aPe = _jeitoDoPiloto is PilotoAPe && !IndoPraPosicaoDeTiro;
            bool iaPraProtecao = IndoPraProtecao;
            if (_jeitoDoPiloto is PilotoDeCarro && DescerPraAcompanhar(Veiculos.AtualDe(_jeitoDoPiloto.Jogador)))
                return;

            // Longe do destino, tirar o carro do aperto vale mais do que largar ele. Perto, quem enxerga vai a pé.
            if (fim.LongePraIrAPe && TirouOCarroPreso(fim))
                return;

            if (VaiTerminarAPe(fim))
            {
                DesligarPiloto(new FimDoPiloto(fim.AvisoIndoAPe), false);
                DescerDoCarro();
                return;
            }

            if (TirouOCarroPreso(fim))
                return;

            var ateOVeiculo = _jeitoDoPiloto as PilotoAteOVeiculo;
            var fuga = _jeitoDoPiloto as PilotoDeFuga;
            DesligarPiloto(fim, false);
            // Preso, ligar o piloto de novo daria no mesmo.
            if (fim.CarroPreso)
                return;
            if (fuga != null)
                DepoisDaFuga(fuga);
            else if (ateOVeiculo != null)
                SeguirDeCarroSePreciso(ateOVeiculo);
            else if (iaPraProtecao)
                ChegouNaProtecao();
            else if (aPe)
                ProtegerSeChegou();
        }

        /// <summary>O jogador mexeu no mapa e o jeito de agora segue o mapa: o piloto já tratou disso.</summary>
        private bool MudouODestino()
        {
            switch (_jeitoDoPiloto.Destino)
            {
                case DestinoDoJeito.Waypoint: return TrocouDeDestino();
                case DestinoDoJeito.Alvo: return LargouOAlvo();
                default: return false;
            }
        }

        /// <summary>Waypoint novo no meio do caminho: troca de destino.</summary>
        private bool TrocouDeDestino()
        {
            // O bipe larga o marcador um pouco antes da chegada: um waypoint velho no mapa não vira destino por isso.
            bool iaProMarcador = _marcadorAoLigar != null;
            if (iaProMarcador && Game.IsMissionActive && !SeguindoMarcador())
                return false;

            Vector3? waypoint = LerDestino();
            // Dentro de um prédio, o objetivo seguinte pode estar a poucos metros do anterior.
            bool outroMarcador = SeguindoMarcador() && _marcadorSeguido != _marcadorAoLigar;
            float mudanca = outroMarcador ? LongePraContinuarM : MudancaDeWaypoint;
            if (waypoint == null || (_pilotoDestino != null
                && Geometria.Distancia2D(waypoint.Value, _pilotoDestino.Value) <= mudanca))
                return false;

            _pilotoDestino = waypoint;
            _marcadorAoLigar = _marcadorSeguido;
            string recusa = _jeitoDoPiloto.RecusaDoDestino(waypoint);
            if (recusa != null)
            {
                Fala.Pedir(recusa + " " + Texto.De("Continuo pro destino anterior."));
                return true;
            }

            _jeitoDoPiloto.IrPara(waypoint.Value);

            // O alvo anda: dizer a distância a cada 30 metros cobriria todo o resto.
            if (!outroMarcador && CarroDoMarcadorSeguido() != null)
                return true;

            float distancia = Geometria.Distancia2D(_jeitoDoPiloto.Jogador.Position, waypoint.Value);
            Fala.Pedir(Texto.De("Novo destino. {0}.", TextoDeDistancia.MetrosOuQuilometros(distancia)));
            return true;
        }

        /// <summary>Seguindo alguém, o jogador escolheu um marcador que não anda: troca pro jeito de ir até lá.</summary>
        private bool LargouOAlvo()
        {
            bool escolheuLugar = SeguindoMarcador() && _marcadorSeguido != _marcadorAoLigar && CarroDoMarcadorSeguido() == null;
            if (!escolheuLugar)
                return false;

            // A missão refaz o marcador da mesma pessoa de um passo pro outro: não é outro alvo.
            if (_jeitoDoPiloto is PilotoAcompanhaPessoa acompanha && PessoaPraAcompanhar() == acompanha.Pessoa)
            {
                _marcadorAoLigar = _marcadorSeguido;
                return false;
            }

            JeitoDeIr anterior = _jeitoDoPiloto;
            _jeitoDoPiloto = null;
            anterior.Encerrar();
            anterior.Jogador.Task.ClearAll();
            LigarPiloto();
            return true;
        }

        /// <summary>O que o jogo fez que impede qualquer piloto de continuar, ou null.</summary>
        private static string MotivoDoJogo(Ped jogador)
        {
            if (!jogador.Exists() || jogador.IsDead)
                return Texto.De("Você morreu.");
            if (Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true))
                return Texto.De("A polícia está prendendo você.");

            bool jogoNoControle = Game.Player.Character != jogador
                || !Game.Player.CanControlCharacter
                || Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING)
                || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
            return jogoNoControle ? Texto.De("O jogo assumiu o controle.") : null;
        }

        /// <param name="fim">O que falar.</param>
        /// <param name="situacaoMudou">
        /// O jogador saiu, morreu ou entrou numa cena: a tarefa dele pode já ser do jogo.
        /// </param>
        private void DesligarPiloto(FimDoPiloto fim, bool situacaoMudou)
        {
            JeitoDeIr jeito = _jeitoDoPiloto;
            _jeitoDoPiloto = null;
            _pilotoDestino = null;

            // Fala antes de mexer no jogo: se a limpeza falhar, o aviso já saiu.
            Ped jogador = jeito.Jogador;
            bool forcadoNoAr = situacaoMudou && jogador.Exists() && !jogador.IsDead && jeito.EstaNoAr;
            Fala.Pedir(forcadoNoAr ? fim.Aviso + " " + Texto.De("Você está no ar.") : fim.Aviso,
                forcadoNoAr ? PrioridadeDaFala.Critica : fim.Prioridade);
            Log.Info(fim.Aviso);
            DiarioDoPiloto.Anotar("desligou: " + fim.Aviso);

            if (!jogador.Exists())
                return;

            jeito.Encerrar();
            if (!situacaoMudou || jeito.TarefaAindaEhMinha())
                jogador.Task.ClearAll();
        }

        /// <summary>Fim do mod: sem isso o personagem continuaria na tarefa do piloto, e ninguém pra soltar.</summary>
        private void EncerrarPiloto()
        {
            if (!_pilotoLigado)
                return;

            try
            {
                DesligarPiloto(new FimDoPiloto(Texto.De("Piloto automático desligado. O mod está encerrando.")), true);
                Fala.Despachar();
            }
            catch (Exception ex)
            {
                Log.Erro("Erro ao encerrar o piloto.", ex);
            }
        }

        /// <summary>
        /// A seta pra cima abre o celular do jogo. Enquanto ela muda a altitude, o
        /// celular fica guardado; se já estiver na mão, as setas são dele.
        /// </summary>
        private void SegurarCelularNoVoo()
        {
            if (_jeitoDoPiloto.TemAltitude && _teclasLigadas
                && _teclas.TeclaDe(Acoes.AumentarAltitudeDoPiloto) == Keys.Up && !CelularNaMao())
                Game.DisableControlThisFrame(GTA.Control.Phone);
        }

        private static bool CelularNaMao() => ScriptRodando(Game.GenerateHash(ScriptDoCelularNaMao));

        /// <summary>
        /// O marcador seguido, se é o do objetivo ou o que tem o waypoint em cima: a posição
        /// dele é exata, e a do waypoint vem sem a altura. Senão o waypoint. Null sem nenhum.
        /// </summary>
        private static Vector3? LerDestino()
        {
            if (!SeguindoMarcador())
                return LerWaypoint();

            Vector3 marcador = _marcadorSeguido.Position;
            bool outroWaypoint = Game.IsWaypointActive
                && Geometria.Distancia2D(World.WaypointPosition, marcador) > MesmoWaypoint;
            return outroWaypoint && !_bipeEhDoObjetivo ? LerWaypoint() : marcador;
        }

        private static bool SeguindoMarcador() => _marcadorSeguido != null && _marcadorSeguido.Exists();

        /// <summary>
        /// Posição do waypoint do mapa, ou null se não há waypoint. A altura é a do
        /// chão exato perto, e a do mapa de alturas longe (o jogo dá Z = 0 ali).
        /// </summary>
        private static Vector3? LerWaypoint()
        {
            if (!Game.IsWaypointActive)
                return null;

            return Terreno.ComAlturaSeFaltar(World.WaypointPosition);
        }
    }
}

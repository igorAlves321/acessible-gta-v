using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Recebe as ordens do menu e roda a equipe: criação, avisos, defesa e os
    /// serviços do mordomo. É quem decide quando todo mundo tem que ir embora.
    /// </summary>
    internal sealed class CentralDeSegurancas
    {
        private static string SemEquipe => Texto.De("Você não tem seguranças.");

        private const int IntervaloDaVigiaMs = 1000;
        private const int EsperaPraReporMs = 10000;
        private const float VelocidadeDeParado = 2f; // m/s

        // Sem inimigo por este tempo, a luta acabou mesmo, e quem cessou fogo volta a defender.
        private const int SemPerigoPraVoltarADefenderMs = 10000;

        // O caminho a pé só existe perto do jogador: mais longe o jogo não carrega o chão por onde andar.
        private const float AlcanceAPe = 300f;

        private readonly EquipeDeSegurancas _equipe = new EquipeDeSegurancas();
        private readonly VeiculoDoMordomo _veiculo = new VeiculoDoMordomo();
        private readonly ReuniaoDaEquipe _reuniao = new ReuniaoDaEquipe();
        private readonly FormacaoDaEquipe _formacao = new FormacaoDaEquipe();
        private readonly Queue<int> _paraRepor = new Queue<int>();
        private readonly Intervalo _vigia = new Intervalo(IntervaloDaVigiaMs);
        private readonly Intervalo _reposicao = new Intervalo(EsperaPraReporMs);
        private readonly Persistencia _semPerigo = new Persistencia();
        private readonly CriadorDeSegurancas _criador;
        private readonly EntregaDeVeiculo _entrega;
        private readonly ViagemComMordomo _viagem;
        private readonly ResgateDeCarro _resgateDeCarro;
        private readonly ResgateDeHelicoptero _resgateDeHelicoptero;
        private readonly ResgateDeBarco _resgateDeBarco;
        private readonly ServicoDoMordomo[] _servicos;
        private readonly Func<Vector3?> _waypoint;
        private readonly AlvoDoJogador _alvo;
        private readonly Func<Ped, string> _quemE;
        private Func<IReadOnlyList<Ped>> _inimigos = () => new Ped[0];
        private Ped _dono;

        /// <param name="naMira">Quem está na mira do jogador agora, ou null.</param>
        /// <param name="quemE">"Homem", "Policial": como falar de uma pessoa.</param>
        public CentralDeSegurancas(Func<Vector3?> waypoint, Func<Ped> naMira, Func<Ped, string> quemE)
        {
            _waypoint = waypoint;
            _alvo = new AlvoDoJogador(naMira);
            _quemE = quemE;
            _criador = new CriadorDeSegurancas(_equipe, _formacao);
            _entrega = new EntregaDeVeiculo(_veiculo);
            _viagem = new ViagemComMordomo(waypoint);
            _resgateDeCarro = new ResgateDeCarro(_veiculo, waypoint);
            _resgateDeHelicoptero = new ResgateDeHelicoptero(_veiculo, waypoint);
            _resgateDeBarco = new ResgateDeBarco(_veiculo, waypoint);
            _servicos = new ServicoDoMordomo[]
                { _entrega, _viagem, _resgateDeCarro, _resgateDeHelicoptero, _resgateDeBarco };
        }

        private static ConfiguracaoDosSegurancas Opcoes => Configuracao.Atual.Segurancas;

        private ServicoDoMordomo ServicoAtual => Array.Find(_servicos, s => s.EmAndamento);

        /// <summary>Tem alguém, ou alguém a caminho.</summary>
        private bool TemEquipe => _equipe.Quantos > 0 || _criador.Ocupado || _paraRepor.Count > 0;

        private bool TemOQueApagar => TemEquipe || _equipe.TemCorpos || _veiculo.Atual != null;

        public bool EhSeguranca(Ped pessoa) => _equipe.Contem(pessoa);

        /// <summary>É o veículo guardado do mordomo, ou tem um segurança dentro.</summary>
        public bool UsaOVeiculo(Vehicle veiculo) => veiculo == _veiculo.Atual || Array.Exists(veiculo.Occupants, EhSeguranca);

        /// <summary>O mordomo vivo, se o jogador não está no mesmo veículo que ele, ou null.</summary>
        public Ped MordomoPraAchar
        {
            get
            {
                Seguranca mordomo = _equipe.Mordomo;
                if (mordomo == null || !mordomo.Vivo)
                    return null;

                Vehicle veiculo = Veiculos.AtualDe(mordomo.Pessoa);
                return veiculo != null && Game.Player.Character.IsInVehicle(veiculo) ? null : mordomo.Pessoa;
            }
        }

        /// <summary>O nome falado, ou null se a pessoa não é segurança.</summary>
        public string NomeDe(Ped pessoa) => _equipe.NomeDe(pessoa);

        // ------------------------------------------------------------------
        // Ciclo
        // ------------------------------------------------------------------

        /// <param name="inimigos">Lido só quando precisa. Não pode conter seguranças.</param>
        /// <param name="semPerigo">True só com uma varredura recente que não achou inimigo.</param>
        /// <param name="calado">Com o menu de pausa aberto, os avisos esperam.</param>
        public void Tick(Func<IReadOnlyList<Ped>> inimigos, Func<bool> semPerigo, bool calado)
        {
            if (!TemOQueApagar)
                return;

            _inimigos = inimigos;
            _alvo.Observar(Game.GameTime);

            string motivo = MotivoPraIremEmbora();
            if (motivo != null)
            {
                string quemFoi = DispensarTudoEDizer();
                if (quemFoi != null)
                    Fala.Pedir(motivo + " " + quemFoi);
                return;
            }

            if (calado || Game.IsCutsceneActive)
            {
                // A espera pelo fim do perigo não pode contar o tempo em que ninguém olhou.
                _semPerigo.Zerar();
                return;
            }

            _criador.Tick();
            _reuniao.Tick();
            foreach (ServicoDoMordomo servico in _servicos)
                servico.Tick();

            if (_vigia.Passou(Game.GameTime))
            {
                Vigiar(inimigos);
                VoltarADefenderSeOPerigoPassou(semPerigo);
            }
        }

        /// <summary>
        /// Apaga tudo que o mod criou aqui. Serve também pra erro, missão e fim do script.
        /// Só fala se o mordomo estava dirigindo o jogador: aí o volante passa pra ele.
        /// </summary>
        public void DispensarTudo()
        {
            Vehicle levando = VeiculoDoMordomoComJogador();
            _paraRepor.Clear();
            _alvo.Esquecer();
            Limpeza.Tentar("o pedido de segurança", _criador.Cancelar);
            Limpeza.Tentar("a reunião dos seguranças", _reuniao.Cancelar);
            foreach (ServicoDoMordomo servico in _servicos)
                Limpeza.Tentar("o serviço do mordomo", servico.Largar);
            _equipe.DispensarTodos();
            Limpeza.Tentar("o volante pro jogador", () => PassarOVolante(levando));
            Limpeza.Tentar("a formação dos seguranças", _formacao.Desfazer);
            Limpeza.Tentar("o veículo do mordomo", _veiculo.Soltar);
        }

        /// <summary>O veículo que o mordomo dirige com o jogador dentro, ou null.</summary>
        private Vehicle VeiculoDoMordomoComJogador()
        {
            Seguranca mordomo = _equipe.Mordomo;
            if (mordomo == null || !mordomo.Vivo)
                return null;

            Vehicle veiculo = Veiculos.AtualDe(mordomo.Pessoa);
            return veiculo != null && veiculo.Driver == mordomo.Pessoa && Game.Player.Character.IsInVehicle(veiculo)
                ? veiculo
                : null;
        }

        /// <summary>Sem o mordomo, o jogador vai pro banco dele. No ar, é isso ou cair sem piloto.</summary>
        private static void PassarOVolante(Vehicle veiculo)
        {
            Ped eu = Game.Player.Character;
            if (veiculo == null || !veiculo.Exists() || veiculo.IsDead || !eu.IsInVehicle(veiculo)
                || !veiculo.IsSeatFree(VehicleSeat.Driver))
                return;

            bool noAr = veiculo.IsInAir;
            eu.SetIntoVehicle(veiculo, VehicleSeat.Driver);
            Fala.Pedir(noAr ? Texto.De("O mordomo saiu. Você está pilotando.") : Texto.De("O volante é seu."),
                PrioridadeDaFala.Critica);
        }

        /// <summary>Por ordem do jogador, o mordomo não sai com ele a bordo no ar.</summary>
        private string MotivoPraNaoDispensarOMordomo()
        {
            Vehicle veiculo = VeiculoDoMordomoComJogador();
            return veiculo != null && veiculo.IsInAir
                ? Texto.De("O mordomo está pilotando com você no ar. Pouse primeiro: escolha Parar o serviço do mordomo.")
                : null;
        }

        /// <summary>Devolve a frase do que sumiu, ou null se nada que o jogador note.</summary>
        private string DispensarTudoEDizer()
        {
            bool equipe = TemEquipe;
            bool veiculo = _veiculo.VaiSumir;
            DispensarTudo();

            if (equipe)
                return veiculo
                    ? Texto.De("Os seguranças e o carro do mordomo foram embora.")
                    : Texto.De("Os seguranças foram embora.");
            return veiculo ? Texto.De("O carro do mordomo foi embora.") : null;
        }

        private string MotivoPraIremEmbora()
        {
            Ped eu = Game.Player.Character;
            if (eu.IsDead)
                return Texto.De("Você morreu.");
            if (Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true))
                return Texto.De("A polícia está prendendo você.");
            if (eu != _dono || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS))
                return Texto.De("Você trocou de personagem.");

            return Game.IsMissionActive && !Opcoes.FicarEmMissoes ? Texto.De("Começou uma missão.") : null;
        }

        private void Vigiar(Func<IReadOnlyList<Ped>> inimigos)
        {
            Ped eu = Game.Player.Character;
            AvisarPerdidos();
            foreach (Seguranca seguranca in _equipe.Todos)
                Acompanhar(seguranca, eu);

            _equipe.ApagarCorposDistantes(eu);
            if (Opcoes.Defender && _equipe.Quantos > 0)
                DefesaDaEquipe.Distribuir(_equipe.Todos, inimigos(), eu);
            if (Opcoes.VoltarSozinhos)
            {
                TrazerAtrasados(eu);
                ReporQuemMorreu();
            }
        }

        private void VoltarADefenderSeOPerigoPassou(Func<bool> semPerigo)
        {
            if (!_equipe.Todos.Any(s => s.SegurandoFogo))
            {
                _semPerigo.Zerar();
                return;
            }

            if (!_semPerigo.Durou(semPerigo(), Game.GameTime, SemPerigoPraVoltarADefenderMs))
                return;

            VoltarTodosADefender();
            if (Opcoes.Defender)
                Fala.Pedir(Texto.De("O perigo passou. Os seguranças voltam a defender."));
        }

        /// <summary>Desfaz o cessar-fogo de todos: vem de uma ordem nova do jogador ou do fim do perigo.</summary>
        private void VoltarTodosADefender()
        {
            foreach (Seguranca seguranca in _equipe.Todos.Where(s => s.Vivo))
                seguranca.VoltarADefender();
        }

        private void AvisarPerdidos()
        {
            foreach (Seguranca perdido in _equipe.RetirarPerdidos())
            {
                bool morreu = perdido.Pessoa.Exists();
                Fala.Pedir(morreu
                    ? Texto.De("{0} morreu.", perdido.Nome)
                    : Texto.De("{0} sumiu do jogo.", perdido.Nome), PrioridadeDaFala.Critica);
                if (!Opcoes.VoltarSozinhos)
                    continue;

                _paraRepor.Enqueue(perdido.Numero);
                _reposicao.Reiniciar(Game.GameTime);
            }

            // Sem ninguém, a formação volta a ser a do jogo. Quem for reposto aplica de novo.
            if (_equipe.Quantos == 0)
                _formacao.Desfazer();
        }

        private static void Acompanhar(Seguranca seguranca, Ped eu)
        {
            seguranca.ManterPosto();
            AvisoDeVida.Conferir(seguranca, Opcoes.AvisarVida);
            if (seguranca.AcabouDeChegar())
                Fala.Pedir(Texto.De("{0} chegou ao waypoint.", seguranca.Nome));
            if (seguranca.Ordem != OrdemDoSeguranca.Seguir)
                return;

            Vector3 lugar = seguranca.Pessoa.Position;
            MudancaDeAtraso mudanca = seguranca.Atraso.Atualizar(Geometria.Distancia2D(eu.Position, lugar), Game.GameTime);
            if (!Opcoes.AvisarDistancia)
                return;

            if (mudanca == MudancaDeAtraso.Alcancou)
                Fala.Pedir(Texto.De("{0} alcançou você.", seguranca.Nome));
            else if (mudanca == MudancaDeAtraso.FicouPraTras)
                Fala.Pedir(Texto.De("{0} ficou pra trás, {1}.", seguranca.Nome, TextoDePosicao.NoChaoAte(lugar)));
        }

        private void TrazerAtrasados(Ped eu)
        {
            if (_reuniao.EmAndamento || !Parado(eu) || Corpo.NoAr(eu) || MomentoDoJogo.MotivoPraNaoAgir() != null)
                return;

            List<Seguranca> atrasados = Livres().FindAll(s => s.Ordem == OrdemDoSeguranca.Seguir && s.Atraso.PraTras);
            if (atrasados.Count > 0)
                _reuniao.Comecar(atrasados);
        }

        private void ReporQuemMorreu()
        {
            if (_paraRepor.Count == 0 || _criador.Ocupado || !_reposicao.Passou(Game.GameTime)
                || MotivoPraNaoCriar() != null)
                return;

            int numero = _paraRepor.Dequeue();
            if (!_equipe.TemNumero(numero))
                _criador.Criar(numero);
        }

        // ------------------------------------------------------------------
        // Ordens pra equipe
        // ------------------------------------------------------------------

        public string LerQuantos() => Texto.De("{0} de {1}", _equipe.Quantos, Opcoes.LimiteValido);

        public string LerEquipe()
        {
            Ped eu = Game.Player.Character;
            List<string> textos = _equipe.Todos.Where(s => s.Vivo).Select(s => s.Descrever(eu)).ToList();
            return textos.Count == 0 ? Texto.De("nenhum segurança") : string.Join(". ", textos);
        }

        public void Chamar()
        {
            string motivo = _criador.Ocupado ? Texto.De("Espere, já vem um segurança.") : MotivoPraNaoCriar();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            int numero = _equipe.PrimeiroNumeroLivre();
            _dono = Game.Player.Character;
            _criador.Criar(numero);
            Fala.Pedir(Texto.De("Chamando {0}.", Seguranca.NomeDoNumero(numero)));
        }

        public void MandarSeguir() => ComEquipe(false, () =>
        {
            VoltarTodosADefender();
            if (TodosNoGrupo(s => s.Seguir()))
                Fala.Pedir(Texto.De("Os seguranças seguem você."));
        });

        /// <summary>Param de atirar e voltam a seguir. A opção "Defender" fica como está.</summary>
        public void CessarFogo() => ComEquipe(false, () =>
        {
            _reuniao.Cancelar();
            _semPerigo.Zerar();
            if (!TodosNoGrupo(s => s.CessarFogo()))
                Fala.Pedir(Texto.De("Cessar fogo."));
            else
                Fala.Pedir(Opcoes.Defender
                    ? Texto.De("Cessar fogo. Os seguranças seguem você e voltam a defender quando o perigo passar.")
                    : Texto.De("Cessar fogo. Os seguranças seguem você."));
        });

        public void MandarFicar() => ComEquipe(true, () =>
        {
            _reuniao.Cancelar();
            VoltarTodosADefender();
            Livres().ForEach(s => s.Ficar());
            Fala.Pedir(Texto.De("Os seguranças ficam aqui."));
        });

        public void MandarAoWaypoint() => ComEquipe(true, () =>
        {
            Vector3? destino = _waypoint();
            string motivo = destino == null ? Texto.De("Marque um waypoint no mapa primeiro.")
                : Geometria.Distancia2D(Game.Player.Character.Position, destino.Value) > AlcanceAPe
                    ? Texto.De("O waypoint está longe demais pros seguranças irem a pé. Até {0}.",
                        TextoDeDistancia.MetrosOuQuilometros(AlcanceAPe))
                : null;
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _reuniao.Cancelar();
            VoltarTodosADefender();
            List<Seguranca> livres = Livres();
            livres.ForEach(s => s.IrPara(destino.Value));
            string posicao = TextoDePosicao.NoChaoAte(destino.Value);
            Fala.Pedir(livres.Count == 1
                ? Texto.De("{0} indo pro waypoint, {1}.", livres[0].Nome, posicao)
                : Texto.De("{0} seguranças indo pro waypoint, {1}.", livres.Count, posicao));
        });

        public void AtacarOAlvo() => ComEquipe(false, () =>
        {
            Ped alvo = _alvo.Escolher(PodeSerAtacado, _inimigos(), Game.GameTime);
            if (alvo == null)
            {
                Fala.Pedir(Texto.De("Nenhum alvo. Mire em alguém e escolha de novo."));
                return;
            }

            _reuniao.Cancelar();
            VoltarTodosADefender();
            List<Seguranca> livres = Livres();
            livres.ForEach(s => s.Atacar(alvo));
            string quem = _quemE(alvo) + ", " + TextoDePosicao.DoJogadorAte(alvo.Position);
            Fala.Pedir(livres.Count == 1
                ? Texto.De("{0} atacando: {1}.", livres[0].Nome, quem)
                : Texto.De("{0} seguranças atacando: {1}.", livres.Count, quem));
        });

        /// <summary>Nem um segurança, nem quem está no veículo do jogador.</summary>
        private bool PodeSerAtacado(Ped pessoa)
        {
            Vehicle meu = Veiculos.AtualDe(Game.Player.Character);
            return !_equipe.Contem(pessoa) && (meu == null || !pessoa.IsInVehicle(meu));
        }

        public void TrazerPraPerto() => ComEquipe(true, () =>
        {
            if (Corpo.NoAr(Game.Player.Character))
                Fala.Pedir(Texto.De("Você está no ar. Desça primeiro."));
            else
                _reuniao.Comecar(Livres());
        });

        public void Curar() => ComEquipe(false, () =>
        {
            int colete = Opcoes.ColeteValido;
            foreach (Seguranca seguranca in _equipe.Todos)
                seguranca.Curar(colete);
            Fala.Pedir(colete > 0
                ? Texto.De("Vida e colete dos seguranças cheios.")
                : Texto.De("Vida dos seguranças cheia. Eles estão sem colete."));
        });

        /// <summary>Passa a formação escolhida pra quem já segue o jogador.</summary>
        public void AplicarFormacao()
        {
            if (_equipe.Quantos > 0)
                _formacao.Aplicar(Opcoes.Formacao);
        }

        /// <summary>Passa a arma escolhida pra quem já está na equipe.</summary>
        public void AplicarArma()
        {
            foreach (Seguranca seguranca in _equipe.Todos.Where(s => s.Vivo))
                EquipamentoDosSegurancas.Armar(seguranca.Pessoa, Opcoes.Arma);
        }

        /// <summary>Passa o estilo de combate escolhido pra quem já está na equipe.</summary>
        public void AplicarEstilo()
        {
            foreach (Seguranca seguranca in _equipe.Todos.Where(s => s.Vivo))
                seguranca.MudarEstilo(Opcoes.Estilo);
        }

        /// <summary>Liga ou desliga a opção "Seguranças invencíveis" em quem já está na equipe.</summary>
        public void AplicarInvencibilidade()
        {
            foreach (Seguranca seguranca in _equipe.Todos.Where(s => s.Vivo))
                seguranca.Pessoa.IsInvincible = Opcoes.Invenciveis;
        }

        /// <summary>Passa a opção "Defender" pra quem já está na equipe.</summary>
        public void AplicarDefesa()
        {
            foreach (Seguranca seguranca in _equipe.Todos.Where(s => s.Vivo))
                seguranca.Defender(Opcoes.Defender);
        }

        public void MandarUmEmbora()
        {
            string motivo = _equipe.Quantos <= 1 ? MotivoPraNaoDispensarOMordomo() : null;
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            if (_equipe.Quantos <= 1)
            {
                MandarTodosEmbora();
                return;
            }

            // O mordomo, que é o primeiro, sai por último.
            Seguranca ultimo = _equipe.Todos[_equipe.Quantos - 1];
            _reuniao.Cancelar();
            _equipe.Dispensar(ultimo);
            Fala.Pedir(Texto.De("{0} foi embora.", ultimo.Nome));
        }

        public void MandarTodosEmbora() => Fala.Pedir(MotivoPraNaoDispensarOMordomo() ?? DispensarTudoEDizer() ?? SemEquipe);

        // ------------------------------------------------------------------
        // Ordens pro mordomo
        // ------------------------------------------------------------------

        public string LerServico() => ServicoAtual?.Situacao ?? (_equipe.Mordomo == null ? Texto.De("nenhum") : Texto.De("livre"));

        public string LerVeiculo() => _veiculo.Descrever();

        public void Buzinar() => _veiculo.Buzinar();

        public void TrazerUltimoVeiculo() => ComMordomoLivre(_entrega.TrazerUltimo);

        public void TrazerCarroNovo() => ComMordomoLivre(_entrega.TrazerNovo);

        /// <summary>O modelo escolhido no menu Criar veículo.</summary>
        public void TrazerModelo(Model modelo, string nome) =>
            ComMordomoLivre(mordomo => _entrega.TrazerModelo(mordomo, modelo, nome));

        public void LevarAoWaypoint() => ComMordomoLivre(_viagem.Partir);

        public void ResgatarDeCarro() => ComMordomoLivre(_resgateDeCarro.Pedir);

        public void ResgatarDeHelicoptero() => ComMordomoLivre(_resgateDeHelicoptero.Pedir);

        public void ResgatarDeBarco() => ComMordomoLivre(_resgateDeBarco.Pedir);

        public void PararServico()
        {
            if (ServicoAtual == null)
                Fala.Pedir(Texto.De("O mordomo não está em serviço."));
            else
                ServicoAtual.Parar();
        }

        /// <summary>Passa a velocidade escolhida pra viagem que já está em andamento.</summary>
        public void AplicarVelocidade() => _viagem.MudarVelocidade(Opcoes.VelocidadeDoMordomoMs);

        private void ComMordomoLivre(Action<Seguranca> ordem)
        {
            Seguranca mordomo = _equipe.Mordomo;
            string motivo = mordomo == null || !mordomo.Vivo ? Texto.De("Você não tem mordomo. Chame um segurança primeiro.")
                : ServicoAtual != null ? Texto.De("O mordomo está ocupado: {0}.", ServicoAtual.Situacao)
                : MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _reuniao.Cancelar();
            ordem(mordomo);
        }

        // ------------------------------------------------------------------

        private void ComEquipe(bool soParado, Action ordem)
        {
            string motivo = _equipe.Quantos == 0 ? SemEquipe
                : MomentoDoJogo.MotivoPraNaoAgir()
                ?? (Livres().Count == 0 ? Texto.De("O mordomo está em serviço e não há outro segurança.") : null)
                ?? (soParado && !Parado(Game.Player.Character) ? Texto.De("Pare o veículo primeiro.") : null);
            if (motivo == null)
                ordem();
            else
                Fala.Pedir(motivo);
        }

        /// <summary>
        /// Dá a ordem de seguir a cada um dos livres. False se algum ficou fora do grupo:
        /// ele já avisou, e "seguem você" seria mentira.
        /// </summary>
        private bool TodosNoGrupo(Func<Seguranca, bool> seguir)
        {
            bool todos = true;
            foreach (Seguranca seguranca in Livres())
                todos &= seguir(seguranca);
            return todos;
        }

        /// <summary>Os vivos que não estão a serviço.</summary>
        private List<Seguranca> Livres()
        {
            bool mordomoOcupado = ServicoAtual != null;
            return _equipe.Todos.Where(s => s.Vivo && !(s.EhMordomo && mordomoOcupado)).ToList();
        }

        private string MotivoPraNaoCriar()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
                return motivo;

            Ped eu = Game.Player.Character;
            if (_equipe.Quantos >= Opcoes.LimiteValido)
                return Texto.De("Você já está no limite, {0}.", LerQuantos());
            if (Pessoas.GrupoCheio(Pessoas.GrupoDoJogador()))
                return Texto.De("Seu grupo está cheio: não cabe mais um segurança.");
            if (Game.IsMissionActive && !Opcoes.FicarEmMissoes)
                return Texto.De("Em missão os seguranças não vêm. Dá pra mudar na opção Ficar em missões.");
            if (eu.IsInWater)
                return Texto.De("Saia da água pra chamar um segurança.");
            if (Corpo.NoAr(eu))
                return Texto.De("Você está no ar. Desça pra chamar um segurança.");

            return Parado(eu) ? null : Texto.De("Pare o veículo pra chamar um segurança.");
        }

        private static bool Parado(Ped eu)
        {
            Vehicle veiculo = Veiculos.AtualDe(eu);
            return veiculo == null || veiculo.Speed < VelocidadeDeParado;
        }
    }
}

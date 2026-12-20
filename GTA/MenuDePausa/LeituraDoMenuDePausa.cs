using System.Collections.Generic;

namespace GtaAcessivel
{
    /// <summary>
    /// Transforma o que o jogo diz do menu de pausa no texto da linha focada: aba,
    /// categoria, opção com valor, comando ou tecla configurada. O conteúdo das outras
    /// abas é com o MapaDoMenu, as EstatisticasDoMenu e os ConteudosDoMenu.
    /// </summary>
    internal sealed class LeituraDoMenuDePausa
    {
        private const string LinhaSemNome = "Item desconhecido";
        private const string ValorPerdido = "Depois de restaurar os padrões, só leio o valor quando o menu fechar.";
        private const string EsperandoTecla = "Aperte a tecla nova. Esc cancela.";
        private const int IntervaloDaTeclaMs = 250;

        private readonly AbasDoMenuDePausa _abas = new AbasDoMenuDePausa();
        private readonly ValoresDoMenu _valores = new ValoresDoMenu();
        private readonly ControlesDoMenu _controles = new ControlesDoMenu();
        private readonly MapaDoMenu _mapa = new MapaDoMenu();
        private readonly PedidoDeRestaurar _restaurar = new PedidoDeRestaurar();
        private readonly EstatisticasDoMenu _estatisticas = new EstatisticasDoMenu();
        private readonly ConteudosDoMenu _conteudos;
        private readonly Intervalo _conferirTecla = new Intervalo(IntervaloDaTeclaMs);

        private FocoDoMenu _lido;
        private FocoDoMenu _candidato;
        private bool _temLeitura;

        // Onde o jogador está, já interpretado.
        private int _categoria;
        private int _estatistica;

        // A aba em que o jogo lembra da categoria: vale até o jogador passar pra outra aba.
        private int _abaLembrada;

        // A última linha da categoria: o jogo lembra dela até o jogador ir pra outra.
        private int? _ultimaOpcao;
        private int? _ultimoComando;

        private OpcaoDoMenu _opcao;
        private bool _avisouSemValor;
        private string _comando;
        private int _grupoDeTeclas;
        private int _linhaDeTecla;
        private string _teclaFalada;   // null fora de uma linha de tecla

        public LeituraDoMenuDePausa(HistoricoDeTextos historico)
        {
            _conteudos = new ConteudosDoMenu(historico);
        }

        /// <summary>Junta a posição ao nome das categorias e das estatísticas ("Áudio, 4 de 12").</summary>
        public bool DizerPosicao { get; set; }

        /// <summary>O nome da aba. Na do mapa, também onde o jogador está.</summary>
        public string AbaAtual => _abas.TelaAtual == TelasDoMenu.AbaMapa
            ? _abas.Atual + ". " + MapaDoMenu.OndeOJogadorEsta() + "."
            : _abas.Atual;

        private bool NoMapa => _lido.NoConteudo && _abas.TelaAtual == TelasDoMenu.AbaMapa;

        public void Reiniciar()
        {
            _abas.Reiniciar();
            _valores.Reiniciar();
            _estatisticas.Reiniciar();
            _mapa.Sair();
            _temLeitura = false;
            _lido = _candidato = default(FocoDoMenu);
            EsquecerAba();
            EsquecerLinha();
        }

        /// <summary>
        /// True se o jogo precisa do tempo andando agora: pra mover o mapa, ou pra acabar de
        /// mudar um valor. Com o tempo parado o valor aceita um toque só, e o menu inteiro
        /// deixa de responder às setas e ao Esc.
        /// </summary>
        public bool PrecisaDoTempo(int agora)
        {
            bool mudando = _controles.MudandoValor(agora);
            return _mapa.PrecisaDoTempo(agora) || (mudando && _lido.NoConteudo);
        }

        /// <summary>As opções que o jogo gravou com outro valor. Só depois de fechar o menu.</summary>
        public List<string> Conferir() => _valores.Conferir();

        /// <summary>O que falar agora, ou null.</summary>
        public string Atualizar(int agora)
        {
            // Lê o Enter antes do foco, porque ele vale pra linha em que o jogador estava.
            bool confirmou = ControlesDoMenu.Confirmou();
            if (_restaurar.Aceitou(TelasDoMenu.RestauraPadroes(_comando), confirmou, agora))
                _valores.Desconfiar();

            string resposta = !AvisoDoJogo.NaTela && confirmou ? ResponderEnter(agora) : null;
            return LerFoco(agora) ?? LerLado(agora) ?? LerTeclaTrocada(agora) ?? LerAoVivo(agora) ?? resposta;
        }

        private string ResponderEnter(int agora)
        {
            if (_teclaFalada != null)
                return Texto.De(EsperandoTecla);

            // Numa lista, o Enter do jogo vale uma seta pra direita. Numa barra, não faz nada.
            return _opcao != null && !_opcao.EhBarra ? MudarSeVale(1, agora) : null;
        }

        private string MudarSeVale(int direcao, int agora) =>
            !_valores.SegueOsToques(_opcao) || _controles.ToqueVale(agora) ? Mudar(direcao) : null;

        /// <summary>O que muda sem o jogo avisar: o cursor do mapa e as listas do Resumo e da aba Jogo.</summary>
        private string LerAoVivo(int agora)
        {
            if (AvisoDoJogo.NaTela)
                return null;

            return NoMapa ? _mapa.Atualizar(agora) : _conteudos.Atualizar(agora);
        }

        private string LerFoco(int agora)
        {
            FocoDoMenu foco = FocoDoMenu.Ler();
            if (_temLeitura && foco.IgualA(_lido))
                return null;

            // Só vale repetido em dois frames, pra não ler um valor de passagem.
            if (!foco.IgualA(_candidato))
            {
                _candidato = foco;
                return null;
            }

            _temLeitura = true;
            _lido = foco;
            Log.Info("Leitor de menu: " + foco + ".");
            if (!foco.NoConteudo)
                return LerAba(foco);

            if (!NoMapa)
                return LerConteudo(foco, agora);

            _mapa.PulouDeMarcador(agora);
            return null;
        }

        private string LerAba(FocoDoMenu foco)
        {
            EsquecerLinha();
            _conteudos.Sair();
            bool voltouDoMapa = _mapa.Sair();
            if (foco.Tela == TelasDoMenu.Nenhuma)
                return voltouDoMapa ? AbaAtual : null;

            string antes = _abas.Atual;
            bool voltouDaLista = foco.Item == -1 && foco.Anterior != foco.Tela;
            _abas.Confirmar(foco.Item == -1 ? foco.Tela : foco.Anterior);
            if (voltouDaLista)
                _abaLembrada = foco.Tela;
            else
                EsquecerAba();

            return voltouDaLista || voltouDoMapa || _abas.Atual != antes ? AbaAtual : null;
        }

        private string LerConteudo(FocoDoMenu foco, int agora)
        {
            // Enter numa linha que não abre lista: o jogador continua nela.
            if (foco.Tela == TelasDoMenu.Nenhuma && !TelasDoMenu.AbreLista(foco.Anterior))
                return _conteudos.Tem && !_conteudos.Dentro ? _conteudos.Entrar(agora) : null;

            EsquecerLinha();
            if (foco.Tela == TelasDoMenu.Nenhuma)
                return LerEntrada(foco, agora);

            // Saindo das teclas, o jogo passa pela aba antes de parar na categoria.
            if (AbasDoMenuDePausa.EhAba(foco.Tela))
                return null;
            if (foco.Item == -1)
                return LerVolta(foco.Tela);

            switch (foco.Tela)
            {
                case TelasDoMenu.EntrandoNasTeclas:
                    return null;
                case TelasDoMenu.ListaDeOpcoes:
                    return FocarOpcao(foco.Item);
                case TelasDoMenu.Estatisticas:
                    return FocarEstatistica(foco.Item, foco.Item);
                case TelasDoMenu.CategoriasDeTeclas:
                    return FocarGrupoDeTeclas(foco.Item);
                case TelasDoMenu.LinhasDeTeclas:
                    return FocarLinhaDeTecla(foco.Item);
            }

            if (TelasDoMenu.EhCategoria(foco.Tela))
                return FocarCategoria(foco.Tela, foco.Item);

            // Um comando vem com um número qualquer na tela, e a posição dele na categoria.
            return _conteudos.Tem ? _conteudos.IrPraLinha(foco.Item, agora) : FocarComando(foco.Item);
        }

        /// <summary>Acabou de entrar numa lista. O jogo diz de onde ele veio, e não a linha focada.</summary>
        private string LerEntrada(FocoDoMenu foco, int agora)
        {
            bool lembra = foco.Anterior == _abaLembrada;
            if (foco.Anterior == TelasDoMenu.AbaEstatisticas)
                return FocarEstatistica(lembra ? _estatistica : foco.Item, foco.Item);

            if (foco.Anterior == TelasDoMenu.CategoriasDeTeclas)
            {
                // Voltando pro mesmo grupo, o jogo lembra da linha.
                if (foco.Item != _grupoDeTeclas)
                    FocarGrupoDeTeclas(foco.Item);

                return FocarLinhaDeTecla(_linhaDeTecla);
            }

            if (AbasDoMenuDePausa.EhAba(foco.Anterior))
            {
                if (lembra && _categoria != TelasDoMenu.Nenhuma)
                    return _conteudos.Focar(_categoria, NomeDaCategoria(_categoria, foco.Item));

                int categoria = TelasDoMenu.CategoriaNaPosicao(foco.Anterior, foco.Item);
                return categoria == TelasDoMenu.Nenhuma ? null : FocarCategoria(categoria, foco.Item);
            }

            _categoria = foco.Anterior;
            if (_conteudos.Tem)
                return _conteudos.Entrar(agora);

            if (_ultimoComando != null)
                return FocarComando(_ultimoComando.Value);

            int? opcao = _ultimaOpcao ?? TelasDoMenu.PrimeiraOpcaoDe(_categoria);
            return opcao == null ? null : FocarOpcao(opcao.Value);
        }

        private string LerVolta(int tela)
        {
            _conteudos.Sair();
            if (tela == TelasDoMenu.Estatisticas)
                return FocarEstatistica(_estatistica, null);

            return tela == TelasDoMenu.CategoriasDeTeclas
                ? TeclasDoJogo.NomeDoGrupo(_grupoDeTeclas)
                : NomeDaCategoria(tela, null);
        }

        /// <param name="linhaDoJogo">A linha que o jogo disse, pra conferir a posição, ou null se ele não disse.</param>
        private string FocarCategoria(int tela, int? linhaDoJogo)
        {
            _categoria = tela;
            EsquecerUltimaLinha();
            return _conteudos.Focar(tela, NomeDaCategoria(tela, linhaDoJogo));
        }

        /// <summary>O nome, e a posição só se a linha que o jogo disse bate com a da tabela.</summary>
        private string NomeDaCategoria(int tela, int? linhaDoJogo)
        {
            string nome = TelasDoMenu.NomeDaCategoria(tela);
            if (!DizerPosicao || !TelasDoMenu.PosicaoDaCategoria(tela, out int indice, out int total))
                return nome;

            return PosicaoConfere(nome, indice, linhaDoJogo) ? PosicaoNaLista.Junto(nome, indice, total) : nome;
        }

        private string FocarEstatistica(int posicao, int? linhaDoJogo)
        {
            _estatistica = posicao;
            bool dizer = DizerPosicao && PosicaoConfere("estatística " + posicao, posicao, linhaDoJogo);
            return _estatisticas.Focar(posicao, dizer) ?? Texto.De(LinhaSemNome);
        }

        /// <summary>Uma posição que não bate com a do jogo sairia errada: aí fica só o nome, e o log anota.</summary>
        private static bool PosicaoConfere(string onde, int indice, int? linhaDoJogo)
        {
            if (linhaDoJogo == null)
                return false;
            if (linhaDoJogo == indice)
                return true;

            Log.Info("Leitor de menu: posição de " + onde + " não bate: tabela " + indice + ", jogo " + linhaDoJogo + ". Falo só o nome.");
            return false;
        }

        private string FocarOpcao(int item)
        {
            EsquecerUltimaLinha();
            _ultimaOpcao = item;
            _opcao = ConfiguracoesDoJogo.DoItem(item);
            if (_opcao == null)
                return Texto.De(LinhaSemNome);

            string valor = _valores.TextoDe(_opcao);
            return valor == null ? _opcao.Nome : _opcao.Nome + ": " + valor;
        }

        private string FocarComando(int posicao)
        {
            EsquecerUltimaLinha();
            _ultimoComando = posicao;
            _comando = TelasDoMenu.ComandoDe(_categoria, posicao);
            return Texto.De(_comando ?? LinhaSemNome);
        }

        private string FocarGrupoDeTeclas(int grupo)
        {
            _grupoDeTeclas = grupo;
            _linhaDeTecla = 0;
            return TeclasDoJogo.NomeDoGrupo(grupo) ?? Texto.De(LinhaSemNome);
        }

        private string FocarLinhaDeTecla(int linha)
        {
            _linhaDeTecla = linha;
            _teclaFalada = TeclasDoJogo.Descrever(_grupoDeTeclas, linha) ?? Texto.De(LinhaSemNome);
            return _teclaFalada;
        }

        /// <summary>Esquerda e direita trocam de aba na barra e mudam o valor numa opção.</summary>
        private string LerLado(int agora)
        {
            int lado = AvisoDoJogo.NaTela ? 0 : ControlesDoMenu.Lado();
            if (!_lido.NoConteudo)
            {
                if (lado != 0)
                    _abas.Mexer(lado, agora);

                if (!_abas.MudouSemAviso(agora))
                    return null;

                EsquecerAba();
                return AbaAtual;
            }

            if (_estatisticas.TemCategoria)
                return lado == 0 ? null : _estatisticas.TrocarPersonagem(lado);
            if (_opcao == null)
                return null;

            string mudou = lado == 0 ? null : MudarSeVale(lado, agora);
            if (_valores.SegueOsToques(_opcao))
                _controles.UmPassoPorToque(_opcao.EhBarra, agora);
            return mudou;
        }

        private string Mudar(int direcao)
        {
            if (_valores.SegueOsToques(_opcao))
            {
                _valores.Andar(_opcao, direcao);
                return _valores.TextoDe(_opcao);
            }

            _valores.Mexer(_opcao);

            // Uma vez por visita à linha: repetir a cada toque só atrapalha.
            if (_avisouSemValor)
                return null;

            _avisouSemValor = true;
            return _opcao is OpcaoSoLida soLida ? soLida.AoMexer() : Texto.De(ValorPerdido);
        }

        /// <summary>Trocar a tecla de um comando não muda o foco: fala quando a resposta do jogo muda.</summary>
        private string LerTeclaTrocada(int agora)
        {
            if (_teclaFalada == null || !_conferirTecla.Passou(agora))
                return null;

            string tecla = TeclasDoJogo.Descrever(_grupoDeTeclas, _linhaDeTecla) ?? Texto.De(LinhaSemNome);
            if (tecla == _teclaFalada)
                return null;

            _teclaFalada = tecla;
            return tecla;
        }

        private void EsquecerAba()
        {
            _abaLembrada = TelasDoMenu.Nenhuma;
            _categoria = TelasDoMenu.Nenhuma;
            _conteudos.Esquecer();
            EsquecerUltimaLinha();
        }

        private void EsquecerUltimaLinha()
        {
            _ultimaOpcao = null;
            _ultimoComando = null;
        }

        private void EsquecerLinha()
        {
            _opcao = null;
            _avisouSemValor = false;
            _estatisticas.Sair();
            _comando = null;
            _teclaFalada = null;
        }
    }
}

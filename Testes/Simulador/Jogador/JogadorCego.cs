using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using GTA;
using GtaAcessivel;

namespace Simulador
{
    /// <summary>
    /// Um jogador cego de mentira. Não vê o mundo: só ouve o que o mod fala (e a
    /// legenda que o mod lê), e age como o docs/ajuda ensina: NumPad Mais pra
    /// escolher o marcador, NumPad asterisco pro piloto, Ctrl+NumPad ponto pra
    /// perguntar onde fica o objetivo, mira presa com o botão direito, F pra
    /// entrar, Enter na tela de falha. Cada coisa que ele faz vai pro diário, com o porquê.
    /// </summary>
    public sealed class JogadorCego
    {
        private enum Plano { Nenhum, Ir, Entrar, Seguir, Lutar, MirarSemAtirar, Proteger, Despistar }

        private readonly Mundo _mundo;
        private readonly ModPrincipal _mod;
        private readonly Diario _diario;

        private Plano _plano;
        private string _objetivo;
        private string _alvo;
        private int _proximaDecisao;
        private int _passoDoPlano;
        private int _planoDesde;
        private int _marcadoresTentados;
        private bool _pilotoLigado;
        private bool _mirando;
        private int _miraDesde;
        private bool _chegou;
        private string _ultimaFala = "";
        private int _ultimaFalaEm;
        private string _teclaDeEntrar;
        private readonly List<(int quando, Action acao)> _agenda = new List<(int, Action)>();
        private readonly HashSet<Control> _segurando = new HashSet<Control>();
        private bool _naTelaDeFalha;
        private string _selecao;
        private int _apertouMarcadorEm;

        public JogadorCego(Mundo mundo, ModPrincipal mod, Diario diario)
        {
            _mundo = mundo;
            _mod = mod;
            _diario = diario;
        }

        // ---------- Ouvir ----------

        private static readonly Regex Imperativo = new Regex(
            @"^(Vá|Volte|Entre|Siga|Persiga|Mire|Mate|Elimine|Atire|Estacione|Despiste|Fuja|Leve|Pegue|Procure|Proteja|Detone|Dirija|Escolha|Saia|Chegue|Ande|Use|Abra|Encontre)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public void Ouviu(Ouvida o)
        {
            if (o.Texto == null) return;
            string t = o.Texto.Trim();
            _ultimaFala = t;
            _ultimaFalaEm = Tempo.Agora;
            if (Regex.IsMatch(t, @"\d+ de \d+, waypoint marcado") || t.StartsWith("Nenhum marcador no mapa"))
                _selecao = t;

            if (t.Contains("Missão falhou") || t.Contains("Morto.") || t.Contains("fracassada", StringComparison.OrdinalIgnoreCase))
                PararTudo("a missão falhou");

            if (Regex.IsMatch(t, @"Tentar de novo: Enter|Tentar novamente: Enter"))
            {
                _naTelaDeFalha = true;
                Agendar(1500, () => Tocar(Control.FrontendAccept, "a tela de falha disse que Enter tenta de novo"));
                return;
            }

            if (Imperativo.IsMatch(t))
            {
                NovoObjetivo(t);
                return;
            }

            Match maisPerto = Regex.Match(t, @"O mais perto: ([^,]+),");
            if (maisPerto.Success)
                _alvo ??= maisPerto.Groups[1].Value.Trim();
            else if (Regex.IsMatch(t, @"^[^,]+, [\d,]+ (metros|metro|quilômetro|quilômetros)") && _plano != Plano.Nenhum && !t.Contains("de ") || Regex.IsMatch(t, @"^[^,]+, [\d,]+ (metros|metro|quilômetro|quilômetros), .*(Ande|Acelere|Vire|meia-volta)"))
                _alvo ??= t.Substring(0, t.IndexOf(',')).Trim();

            Match entrar = Regex.Match(t, @"Pra entrar, chegue perto e aperte (\S+)\.");
            if (entrar.Success) _teclaDeEntrar = entrar.Groups[1].Value;

            if (Regex.IsMatch(t, @"^(Chegou ao destino|Chegou ao marcador|Você chegou ao waypoint|Chegou:)"))
            {
                _chegou = true;
                _pilotoLigado = false;
            }

            if (t.StartsWith("Piloto automático desligado") || t.StartsWith("Piloto desligado"))
                _pilotoLigado = false;
            if (t.StartsWith("Piloto automático passeando") || t.StartsWith("Piloto automático indo") || t.StartsWith("Andando até") || t.StartsWith("Piloto em corrida") || t.StartsWith("Novo destino"))
                _pilotoLigado = true;

            OuviuAjuda(t);
        }

        /// <summary>A caixa de ajuda lida pelo mod: "Aperte Q pra se proteger." O jogador faz o que ela diz.</summary>
        private void OuviuAjuda(string t)
        {
            Match m = Regex.Match(t, @"(?:Aperte|Pressione|Use) (seta pra cima|Enter|Q|F|E|botão direito do mouse|botão esquerdo do mouse)\b", RegexOptions.IgnoreCase);
            if (!m.Success) return;
            Control? c = m.Groups[1].Value.ToLowerInvariant() switch
            {
                "seta pra cima" => Control.PhoneUp,
                "enter" => Control.PhoneSelect,
                "q" => Control.Cover,
                "f" => Control.Enter,
                "e" => Control.Context,
                "botão direito do mouse" => Control.Aim,
                "botão esquerdo do mouse" => Control.Attack,
                _ => null,
            };
            if (c == null || c == Control.Aim || c == Control.Attack || c == Control.Enter) return; // esses o plano já usa
            Agendar(1200, () => Tocar(c.Value, "a ajuda do jogo, lida pelo mod, mandou apertar " + m.Groups[1].Value));
        }

        private void NovoObjetivo(string t)
        {
            if (t == _objetivo) return;
            PararTudo(null);
            _objetivo = t;
            _alvo = null;
            _chegou = false;
            _marcadoresTentados = 0;
            _passoDoPlano = 0;
            _planoDesde = Tempo.Agora;
            _naTelaDeFalha = false;

            string s = t.ToLowerInvariant();
            if (s.StartsWith("siga") || s.StartsWith("persiga")) _plano = Plano.Seguir;
            else if (s.StartsWith("mate") || s.StartsWith("elimine") || s.StartsWith("atire")) _plano = Plano.Lutar;
            else if (s.StartsWith("mire")) _plano = Plano.MirarSemAtirar;
            else if (s.StartsWith("proteja")) _plano = Plano.Proteger;
            else if (s.StartsWith("despiste")) _plano = Plano.Despistar;
            else if (s.StartsWith("entre") || s.StartsWith("pegue") || s.StartsWith("escolha")) _plano = Plano.Entrar;
            else if (s.StartsWith("detone") || s.StartsWith("use")) _plano = Plano.Nenhum; // a ajuda diz a tecla
            else _plano = Plano.Ir;

            _diario.Jogador($"ouviu o objetivo \"{t}\" e decide: {DescreverPlano()}.");
            _proximaDecisao = Tempo.Agora + 1500; // deixa o mod terminar de falar o rumo
        }

        private string DescreverPlano() => _plano switch
        {
            Plano.Ir => "escolher o marcador do objetivo com NumPad Mais e ir com o piloto (NumPad asterisco)",
            Plano.Entrar => "ir até o veículo com o piloto e apertar F perto dele",
            Plano.Seguir => "escolher o marcador de quem seguir e ligar o piloto, que persegue",
            Plano.Lutar => "segurar o botão de mirar (a mira presa vira pro inimigo) e atirar",
            Plano.MirarSemAtirar => "virar a câmera pro lado que o mod diz e segurar o botão de mirar, sem atirar",
            Plano.Proteger => "ir até o marcador com o piloto e apertar Q",
            Plano.Despistar => "ligar o piloto e sair dali",
            _ => "esperar a ajuda dizer a tecla",
        };

        // ---------- Agir ----------

        public void Passo()
        {
            foreach (var item in _agenda.Where(a => a.quando <= Tempo.Agora).ToList())
            {
                _agenda.Remove(item);
                item.acao();
            }

            if (Tempo.Agora < _proximaDecisao || _naTelaDeFalha)
                return;
            // Pra escolher o caminho ele espera o leitor terminar; pra atirar, não.
            if (Ouvido.LeitorFalando && _plano != Plano.Lutar)
                return;

            switch (_plano)
            {
                case Plano.Ir:
                case Plano.Entrar:
                case Plano.Proteger:
                    Navegar();
                    break;
                case Plano.Seguir:
                    Seguir();
                    break;
                case Plano.Lutar:
                    Lutar(atirar: true);
                    break;
                case Plano.MirarSemAtirar:
                    MirarComARumo();
                    break;
                case Plano.Despistar:
                    Despistar();
                    break;
            }
        }

        private void Navegar()
        {
            switch (_passoDoPlano)
            {
                case 0:
                    _selecao = null;
                    _apertouMarcadorEm = Tempo.Agora;
                    Apertar(Acoes.ProximoMarcador, "escolher o marcador do objetivo" + (_alvo != null ? $" ({_alvo})" : ""));
                    _marcadoresTentados++;
                    _passoDoPlano = 1;
                    Esperar(2500);
                    return;

                case 1:
                    // O mod disse o nome do marcador escolhido: é o alvo do objetivo?
                    string selecao = _selecao ?? "";
                    Match total = Regex.Match(selecao, @"(\d+) de (\d+), waypoint marcado");
                    bool bate = _alvo == null || selecao.StartsWith(_alvo, StringComparison.OrdinalIgnoreCase);
                    if (total.Success && !bate && _marcadoresTentados < int.Parse(total.Groups[2].Value))
                    {
                        _diario.Jogador($"o marcador escolhido não é \"{_alvo}\": passa pro próximo.");
                        _passoDoPlano = 0;
                        return;
                    }
                    if (!total.Success)
                    {
                        _diario.Jogador("não ouviu nenhum marcador escolhido. Pergunta onde fica o objetivo.");
                        Apertar(Acoes.OndeFicaOObjetivo, "perguntar onde fica o objetivo");
                        _passoDoPlano = 0;
                        Esperar(6000);
                        return;
                    }
                    if (_mundo.Eu.Veiculo == null && _plano == Plano.Ir && DistanciaDita(selecao) > 150)
                    {
                        _diario.Jogador("o destino está longe e ele está a pé. Vai com o piloto a pé mesmo.");
                    }
                    _chegou = false;
                    if (_pilotoLigado)
                        _diario.Jogador("o piloto já está ligado e disse o destino novo: não aperta de novo (desligaria).");
                    else
                        Apertar(Acoes.AlternarPilotoAutomatico, "ligar o piloto até o marcador");
                    _pilotoLigado = true;
                    _passoDoPlano = 2;
                    Esperar(3000);
                    return;

                case 2:
                    if (_chegou || PertoPelaFala())
                    {
                        _passoDoPlano = 3;
                        return;
                    }
                    if (!_pilotoLigado && Tempo.Agora - _ultimaFalaEm > 3000)
                    {
                        _diario.Jogador("o piloto desligou antes de chegar: escolhe o marcador e liga de novo.");
                        _passoDoPlano = 0;
                        _marcadoresTentados = 0;
                        return;
                    }
                    // De vez em quando pergunta onde está, como quem confere o caminho.
                    if (Tempo.Agora - _planoDesde > 45000 && Tempo.Agora - _ultimaFalaEm > 15000)
                    {
                        Apertar(Acoes.OndeFicaOObjetivo, "conferir quanto falta");
                        Esperar(4000);
                        return;
                    }
                    Esperar(1000);
                    return;

                case 3:
                    if (_plano == Plano.Entrar && _mundo.Eu.Veiculo == null)
                    {
                        Tocar(Control.Enter, "o piloto chegou perto do veículo: aperta F pra entrar" + (_teclaDeEntrar != null ? $" (o mod disse a tecla {_teclaDeEntrar})" : ""));
                        _passoDoPlano = 4;
                        Esperar(3000);
                        return;
                    }
                    if (_plano == Plano.Proteger)
                    {
                        Tocar(Control.Cover, "chegou no ponto de proteção: aperta Q");
                    }
                    _passoDoPlano = _mundo.Eu.Veiculo == null ? 5 : 7;
                    Esperar(4000);
                    return;

                case 4:
                    // Ainda não entrou? Chega mais perto pelas teclas que o mod diz.
                    _passoDoPlano = 5;
                    Esperar(1500);
                    return;

                case 5:
                    Apertar(Acoes.OndeFicaOObjetivo, "conferir se chegou mesmo no alvo");
                    _passoDoPlano = 6;
                    Esperar(2500);
                    return;

                case 6:
                    if (AndarPelasTeclasDitas()) return;
                    _passoDoPlano = 7;
                    Esperar(2000);
                    return;

                default:
                    // Cumprido do jeito dele: se o objetivo não mudou em um tempo, tenta de novo do começo.
                    if (Tempo.Agora - _planoDesde > 20000 && Tempo.Agora - _ultimaFalaEm > 20000)
                    {
                        _diario.Jogador("nada novo depois de chegar. Tenta de novo: escolhe o marcador outra vez.");
                        _passoDoPlano = 0;
                        _marcadoresTentados = 0;
                    }
                    Esperar(2000);
                    return;
            }
        }

        /// <summary>
        /// Perto do alvo a pé, anda com as teclas que o mod disse ("Ande com S e A"), um
        /// pouco de cada vez, e pergunta de novo. Falso se a fala não dá pra usar.
        /// </summary>
        private bool AndarPelasTeclasDitas()
        {
            if (_mundo.Eu.Veiculo != null) return false;
            float d = DistanciaDita(_ultimaFala);
            Match teclas = Regex.Match(_ultimaFala, @"Ande com ([WASD])(?: e ([WASD]))?\.");
            if (d <= 0 || d > 12 || !teclas.Success) return false;
            var controles = teclas.Groups.Cast<Group>().Skip(1).Where(g => g.Success).Select(g => g.Value switch
            {
                "W" => Control.MoveUpOnly, "S" => Control.MoveDownOnly, "A" => Control.MoveLeftOnly, _ => Control.MoveRightOnly,
            }).ToList();
            int ms = (int)Math.Max(300, d / 5f * 1000f * 0.8f);
            _diario.Jogador($"o mod disse {d:0.#} m e \"Ande com {string.Join(" e ", teclas.Groups.Cast<Group>().Skip(1).Where(g => g.Success).Select(g => g.Value))}\": anda assim por {ms / 1000.0:0.0} s.");
            foreach (Control c in controles) Segurar(c, null);
            Agendar(ms, () => { foreach (Control c in controles) Soltar(c, null); });
            _passoDoPlano = _plano == Plano.Entrar ? 3 : 5;
            Esperar(ms + 800);
            return true;
        }

        private void Seguir()
        {
            if (_passoDoPlano < 2)
            {
                Navegar();
                return;
            }
            // Seguindo: só confere se o piloto ainda está ligado.
            if (!_pilotoLigado && Tempo.Agora - _ultimaFalaEm > 3000)
            {
                _diario.Jogador("o piloto desligou no meio da perseguição: escolhe o marcador e liga de novo.");
                _passoDoPlano = 0;
                _marcadoresTentados = 0;
            }
            Esperar(1500);
        }

        private void Lutar(bool atirar)
        {
            if (!_mirando)
            {
                Segurar(Control.Aim, "segurar o botão de mirar pra prender a mira no inimigo");
                _mirando = true;
                _miraDesde = Tempo.Agora;
                Esperar(700);
                return;
            }

            bool presa = Tempo.Agora - _ultimaFalaEm < 6000 && _ultimaFala.StartsWith("Mira presa");
            if (atirar)
            {
                if (presa || Tempo.Agora - _miraDesde > 2000)
                {
                    Segurar(Control.Attack, null);
                    Agendar(250, () => Soltar(Control.Attack, null));
                }
            }

            // A cada 4 s solta e mira de novo: a mira presa pega o próximo.
            if (Tempo.Agora - _miraDesde > 4000)
            {
                Soltar(Control.Aim, null);
                Soltar(Control.Attack, null);
                _mirando = false;
                Esperar(300);
                return;
            }
            Esperar(350);
        }

        private int _giros;

        /// <summary>Pros reféns: a mira presa só pega inimigo, então ele vira a câmera pelo que o mod diz do marcador.</summary>
        private void MirarComARumo()
        {
            switch (_passoDoPlano)
            {
                case 0:
                    Apertar(Acoes.OndeFicaOObjetivo, "perguntar pra que lado está o alvo da mira");
                    _passoDoPlano = 1;
                    Esperar(3000);
                    return;
                case 1:
                    string f = _ultimaFala;
                    int lado = f.Contains("à esquerda") || f.Contains("pela esquerda") ? -1 : f.Contains("à direita") || f.Contains("pela direita") ? 1 : f.Contains("atrás") ? 1 : 0;
                    if (lado != 0 && _giros < 12)
                    {
                        _giros++;
                        Segurar(lado < 0 ? Control.LookLeftOnly : Control.LookRightOnly, $"virar a câmera pra {(lado < 0 ? "esquerda" : "direita")}, como o mod disse");
                        Agendar(400, () => Soltar(lado < 0 ? Control.LookLeftOnly : Control.LookRightOnly, null));
                        _passoDoPlano = 0;
                        Esperar(900);
                        return;
                    }
                    _giros = 0;
                    Segurar(Control.Aim, "o alvo está à frente: segura o botão de mirar e varre devagar, esperando o mod dizer quem está na mira");
                    _varrida = 0;
                    _passoDoPlano = 2;
                    Esperar(800);
                    return;
                case 2:
                    // O mod fala quem entra na mira ("Homem, 8 metros."): achou, segura um pouco.
                    if (Tempo.Agora - _ultimaFalaEm < 1200 && Regex.IsMatch(_ultimaFala, @"^[^,]+, [\d,]+ metros?\.$"))
                    {
                        _diario.Jogador($"o mod disse \"{_ultimaFala}\" com a mira: segura ali.");
                        Agendar(1500, () => Soltar(Control.Aim, null));
                        _passoDoPlano = 0;
                        Esperar(2500);
                        return;
                    }
                    if (_varrida >= 10)
                    {
                        Soltar(Control.Aim, "varreu e o mod não disse ninguém na mira");
                        _passoDoPlano = 0;
                        Esperar(1000);
                        return;
                    }
                    // Vai e volta, abrindo: 1 passo pra um lado, 2 pro outro, 3...
                    int sentido = _varrida % 2 == 0 ? 1 : -1;
                    int passos = _varrida + 1;
                    Control olhar = sentido > 0 ? Control.LookRightOnly : Control.LookLeftOnly;
                    _mundo.Apertados.Add(olhar);
                    Agendar(80 * passos, () => _mundo.Apertados.Remove(olhar));
                    _varrida++;
                    Esperar(80 * passos + 700);
                    return;
            }
        }

        private int _varrida;

        private void Despistar()
        {
            if (_mundo.Eu.Veiculo == null && _passoDoPlano == 0)
            {
                _diario.Jogador("está a pé: corre pra frente.");
                Segurar(Control.MoveUpOnly, null);
                _passoDoPlano = 1;
            }
            else if (_mundo.Eu.Veiculo != null && !_pilotoLigado)
            {
                Apertar(Acoes.AlternarPilotoAutomatico, "ligar o piloto pra sair da área da polícia");
                _pilotoLigado = true;
            }
            Esperar(5000);
        }

        // ---------- Mãos ----------

        private void Apertar(string acao, string porque)
        {
            Keys tecla = TeclaDe(acao);
            _diario.Jogador($"aperta {NomeDaTecla(tecla)} ({porque}).");
            var e = new KeyEventArgs(tecla);
            _mod.DispararTeclaDesceu(e);
            _mod.DispararTeclaSubiu(e);
        }

        private static Keys TeclaDe(string acao)
        {
            string texto = Configuracao.Atual.Teclas.TryGetValue(acao, out string t) ? t : "";
            return Teclas.TentarLer(texto, out Keys k) ? k : Keys.None;
        }

        private static string NomeDaTecla(Keys k) => k.ToString()
            .Replace("Add", "NumPad Mais").Replace("Multiply", "NumPad asterisco").Replace("Decimal", "NumPad ponto")
            .Replace("Subtract", "NumPad Menos").Replace(", Control", "").Insert(0, (k & Keys.Control) != 0 ? "Ctrl+" : "");

        private void Tocar(Control c, string porque)
        {
            if (porque != null) _diario.Jogador($"aperta {NomeDoControle(c)} ({porque}).");
            _mundo.Apertados.Add(c);
            Agendar(120, () => _mundo.Apertados.Remove(c));
        }

        private void Segurar(Control c, string porque)
        {
            if (porque != null) _diario.Jogador($"segura {NomeDoControle(c)} ({porque}).");
            _mundo.Apertados.Add(c);
            _segurando.Add(c);
        }

        private void Soltar(Control c, string porque)
        {
            if (porque != null) _diario.Jogador($"solta {NomeDoControle(c)} ({porque}).");
            _mundo.Apertados.Remove(c);
            _segurando.Remove(c);
        }

        private void PararTudo(string porque)
        {
            foreach (Control c in _segurando.ToList()) Soltar(c, null);
            _mirando = false;
            if (porque != null)
            {
                _plano = Plano.Nenhum;
                _objetivo = null;
            }
        }

        private void Agendar(int ms, Action a) => _agenda.Add((Tempo.Agora + ms, a));

        private void Esperar(int ms) => _proximaDecisao = Tempo.Agora + ms;

        private static string NomeDoControle(Control c) => c switch
        {
            Control.Aim => "o botão direito do mouse (mirar)",
            Control.Attack => "o botão esquerdo do mouse (atirar)",
            Control.Enter => "F (entrar no veículo)",
            Control.Cover => "Q (proteção)",
            Control.FrontendAccept => "Enter",
            Control.PhoneUp => "a seta pra cima (celular)",
            Control.PhoneSelect => "Enter (no celular)",
            Control.MoveUpOnly => "W",
            Control.LookLeftOnly => "o mouse pra esquerda",
            Control.LookRightOnly => "o mouse pra direita",
            _ => c.ToString(),
        };

        private static float DistanciaDita(string fala)
        {
            Match m = Regex.Match(fala, @"([\d,]+) (metros|metro|quilômetro|quilômetros)");
            if (!m.Success) return 0;
            float n = float.Parse(m.Groups[1].Value.Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture);
            return m.Groups[2].Value.StartsWith("quil") ? n * 1000 : n;
        }

        /// <summary>Se a última fala de rumo diz que o alvo está a poucos metros.</summary>
        private bool PertoPelaFala() =>
            Tempo.Agora - _ultimaFalaEm < 5000 && _alvo != null && _ultimaFala.StartsWith(_alvo) && DistanciaDita(_ultimaFala) is float d && d > 0 && d < 4;
    }
}

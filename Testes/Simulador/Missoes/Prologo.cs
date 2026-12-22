using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace Simulador
{
    /// <summary>Prologue: o assalto em Ludendorff, do jeito dos guias (gta-v-missoes/grupo1.md).</summary>
    public sealed class Prologo : Missao
    {
        public override string Nome => "Prologue (Prólogo)";

        public override string Simplificacoes =>
            "a troca forçada pro Trevor vira automática (a roda de personagens lê a memória do jogo, que o mock não tem); " +
            "o celular abre e detona com as teclas que a ajuda diz, sem a tela do celular; a fuga de carro é um ponto a 600 m em linha reta, " +
            "sem estrada, bloqueio nem trem; as ondas de policiais são grupos parados atirando; mirar nos reféns vale com a mira a até 15 graus deles.";

        private static readonly Vector3 Banco = new Vector3(5310f, -5200f, 83f);

        private Coisa _brad, _trevor, _carro;
        private readonly List<Coisa> _refens = new List<Coisa>();
        private readonly HashSet<Coisa> _refensMirados = new HashSet<Coisa>();
        private bool _celularAberto, _detonou, _protegido;
        private List<Coisa> _onda = new List<Coisa>();
        private int _emboscadaDesde;

        public override void Montar()
        {
            Lugar(Banco.X, Banco.Y, Banco.Z, 120, "Ludendorff, rua do banco", null, "PROL", "Ludendorff");
            Lugar(Banco.X + 300, Banco.Y - 300, Banco.Z, 700, "Estrada de Ludendorff", null, "PROL", "Ludendorff");
            M.Eu = M.CriarPessoa(PedHash.Michael, Banco, 0, "Michael", Lado.Jogador);
            M.Eu.Arma = (uint)WeaponHash.CarbineRifle;
            M.Eu.Municao = 300;
            _brad = M.CriarPessoa(PedHash.Brad, Banco + V(1.5f, -1, 0), 0, "Brad", Lado.Amigo);
            _trevor = M.CriarPessoa(PedHash.Trevor, Banco + V(-1.5f, -1, 0), 0, "Trevor", Lado.Amigo);
            _brad.Vida = _trevor.Vida = 1000;
        }

        public override List<Etapa> Etapas() => new List<Etapa>
        {
            new Etapa
            {
                Nome = "Cena de abertura",
                Cena = true,
                NomeDaCena = "pro_mcs_1",
                Falas = { "Trevor: Todo mundo no chão!", "Michael: Ninguém se mexe e ninguém se machuca.", "Brad: Vamos logo com isso." },
            },
            new Etapa
            {
                Nome = "Mirar nos três reféns",
                Objetivo = "Mire nos ~r~reféns~s~.",
                AoComecar = () =>
                {
                    _refens.Clear();
                    _refensMirados.Clear();
                    Teleportar(Banco, 0);
                    _refens.Add(M.CriarPessoa(PedHash.Bankman, Banco + V(-4, 7, 0), 180, "refém 1"));
                    _refens.Add(M.CriarPessoa(PedHash.Business01AMY, Banco + V(0, 9, 0), 180, "refém 2"));
                    _refens.Add(M.CriarPessoa(PedHash.Business01AFY, Banco + V(5, 6, 0), 180, "refém 3"));
                    foreach (Coisa r in _refens) M.Marcar(r, BlipColor.Red);
                },
                Concluida = () =>
                {
                    if (M.Apertado(Control.Aim))
                    {
                        Coisa mirado = _refens.FirstOrDefault(r => !_refensMirados.Contains(r) && Vector3.Angle(M.DirecaoDaCamera, r.Onde - M.Eu.Onde) <= 15f);
                        if (mirado != null)
                        {
                            _refensMirados.Add(mirado);
                            M.Contar($"o jogador mirou no {mirado} ({_refensMirados.Count} de 3): ele se tranca na sala dos fundos.");
                            foreach (Blip b in M.Marcadores.Where(b => M.DonoDe(b) == mirado).ToList()) M.RemoverMarcador(b);
                        }
                    }
                    return _refensMirados.Count == 3;
                },
                Falha = () => _refens.Any(r => r.Morta) ? "Um refém morreu." : null,
                Pular = () => { foreach (Coisa r in _refens) _refensMirados.Add(r); },
                LimiteMs = 180000,
            },
            new Etapa
            {
                Nome = "Detonar a porta do cofre pelo celular",
                Objetivo = "Use o ~g~celular~s~ pra detonar a carga.",
                Ajuda = "Aperte ~INPUT_CELLPHONE_UP~ pra pegar o celular.",
                AoComecar = () => { _celularAberto = false; _detonou = false; },
                Concluida = () =>
                {
                    if (!_celularAberto && M.AcabouDeApertar(Control.PhoneUp))
                    {
                        _celularAberto = true;
                        M.Ajuda = "Aperte ~INPUT_CELLPHONE_SELECT~ pra ligar pro Detonar.";
                        M.AjudaNaTela = true;
                        M.Contar("o celular abriu; a ajuda muda pra tecla de ligar.");
                    }
                    else if (_celularAberto && (M.AcabouDeApertar(Control.PhoneSelect) || M.AcabouDeApertar(Control.FrontendAccept)))
                    {
                        _detonou = true;
                        M.Contar("a carga explodiu a porta do cofre.");
                    }
                    return _detonou;
                },
                Pular = () => _detonou = true,
                LimiteMs = 120000,
            },
            new Etapa
            {
                Nome = "Entrar no cofre",
                Objetivo = "Vá até o ~y~cofre~s~.",
                AoComecar = () => M.Marcar(Banco + V(0, 16, 0), BlipColor.Yellow),
                Concluida = () => Perto(M.Eu, Banco + V(0, 16, 0), 2.5f),
                Pular = () => Teleportar(Banco + V(0, 16, 0), 0),
            },
            new Etapa
            {
                Nome = "Troca pro Trevor e o tiro no segurança",
                Falas = { "Brad: Cuidado, tem um segurança!" },
                Objetivo = "Mate o ~r~segurança~s~.",
                AoComecar = () =>
                {
                    // Simplificação: o jogo troca pro Trevor sozinho.
                    M.Contar("o jogo troca pro Trevor (simplificado: sem a roda de personagens).");
                    Coisa michael = M.Eu;
                    M.Eu = _trevor;
                    _trevor.Posicao = Banco + V(0, 14, 0);
                    _trevor.Arma = (uint)WeaponHash.CarbineRifle;
                    _trevor.Municao = 300;
                    _trevor.Lado = Lado.Jogador;
                    michael.Lado = Lado.Amigo;
                    _trevor = michael;
                    Coisa seg = M.CriarPessoa(PedHash.Security01SMM, Banco + V(0.8f, 20.3f, 0), 180, "segurança", Lado.Neutro);
                    // No jogo ele segura o Michael, e ninguém o trata como inimigo até o refém morrer.
                    seg.Arma = (uint)WeaponHash.Pistol;
                    seg.Vida = 60;
                    michael.Tarefa = null; // preso pelo segurança, não segue o que o piloto mandou
                    michael.Posicao = Banco + V(0, 20, 0);
                    M.Marcar(seg, BlipColor.Red2);
                },
                Concluida = () => !M.Pessoas.Any(p => p.Rotulo == "segurança" && !p.Morta),
                Falha = () => _brad.Morta ? "O Brad morreu." : _trevor.Morta ? "O Michael morreu." : null,
                Pular = () => { foreach (Coisa p in M.Pessoas.Where(p => p.Rotulo == "segurança")) p.Vida = 0; },
            },
            new Etapa
            {
                Nome = "Se proteger atrás da caixa",
                Objetivo = "Proteja-se atrás da ~y~caixa~s~.",
                Ajuda = "Aperte ~INPUT_COVER~ pra se proteger.",
                AoComecar = () => { _protegido = false; M.Marcar(Banco + V(-3, 20, 0), BlipColor.Yellow); },
                Concluida = () =>
                {
                    if (Perto(M.Eu, Banco + V(-3, 20, 0), 3f) && (M.AcabouDeApertar(Control.Cover) || M.EmCobertura)) _protegido = true;
                    return _protegido;
                },
                Pular = () => Teleportar(Banco + V(-3, 20, 0), 0),
            },
            new Etapa
            {
                Nome = "Tiroteio na saída do banco",
                Falas = { "Trevor: Polícia lá fora! Vamos!" },
                Objetivo = "Mate os ~r~policiais~s~.",
                AoComecar = () =>
                {
                    _onda = new List<Coisa>();
                    for (int i = 0; i < 6; i++)
                        _onda.Add(Inimigo(PedHash.Cop01SMY, Banco + V(-15 + i * 6, 45 + (i % 2) * 8, 0), "policial " + (i + 1), 1.5f));
                    foreach (Coisa c in _onda) M.Marcar(c, BlipColor.Red);
                },
                Concluida = () => _onda.All(c => c.Morta),
                Falha = () => _brad.Morta ? "O Brad morreu." : null,
                Pular = () => { foreach (Coisa c in _onda) c.Vida = 0; },
            },
            new Etapa
            {
                Nome = "Entrar no carro de fuga",
                Objetivo = "Entre no ~b~carro de fuga~s~.",
                AoComecar = () =>
                {
                    _carro = M.CriarVeiculo(VehicleHash.RancherXL2, Banco + V(10, 70, 0), 90, "carro de fuga");
                    _carro.DaMissao = true;
                    M.Marcar(_carro, BlipColor.Blue);
                },
                Concluida = () => NoVeiculo(_carro),
                Falha = () => _carro.Morta ? "O carro de fuga foi destruído." : null,
                Pular = () => M.Entrar(M.Eu, _carro),
            },
            new Etapa
            {
                Nome = "A fuga de carro",
                Falas = { "Brad: Pisa fundo, Michael!" },
                Objetivo = "Fuja pela ~y~estrada~s~.",
                AoComecar = () => M.Marcar(Banco + V(450, -350, 0), BlipColor.Yellow),
                Concluida = () => Perto(M.Eu, Banco + V(450, -350, 0), 20f),
                Falha = () => _carro.Morta ? "O carro de fuga foi destruído." : null,
                Pular = () => { M.Entrar(M.Eu, _carro); _carro.Posicao = Banco + V(450, -350, 0); },
            },
            new Etapa
            {
                Nome = "A emboscada final",
                Falas = { "Trevor: Bloqueio! Sai do carro e atira!" },
                Objetivo = "Mate os ~r~policiais~s~.",
                AoComecar = () =>
                {
                    _emboscadaDesde = Tempo.Agora;
                    if (M.Eu.Veiculo != null) M.Sair(M.Eu);
                    _onda = new List<Coisa>();
                    for (int i = 0; i < 5; i++)
                        _onda.Add(Inimigo(PedHash.Cop01SMY, M.Eu.Onde + V(-20 + i * 10, 35, 0), "policial da emboscada " + (i + 1), 1.5f));
                    foreach (Coisa c in _onda) M.Marcar(c, BlipColor.Red);
                },
                Concluida = () => _onda.All(c => c.Morta),
                Pular = () => { foreach (Coisa c in _onda) c.Vida = 0; },
            },
            new Etapa
            {
                Nome = "Cena final",
                Cena = true,
                NomeDaCena = "pro_mcs_7_concat",
                Falas = { "Michael: Vai, Trevor!" },
            },
        };
    }
}

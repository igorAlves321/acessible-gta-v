using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace Simulador
{
    /// <summary>Repossession: ir até Vespucci, procurar a moto nas garagens, o tiroteio com os Vagos e levar a moto.</summary>
    public sealed class Repossession : Missao
    {
        public override string Nome => "Repossession (a missão seguinte)";

        public override string Simplificacoes =>
            "sem ruas: o piloto vai em linha reta; os Vagos ficam parados atirando, sem sacada nem andaime (o mundo falso é plano); " +
            "o motoqueiro não foge: a moto fica parada do outro lado da cerca, e a cerca não existe; o rastro de gasolina e o botijão ficam de fora.";

        private static readonly Vector3 CasaDoFranklin = new Vector3(-14f, -1442f, 31f);
        private static readonly Vector3 Beco = new Vector3(-1140f, -1560f, 4f);
        private static readonly Vector3 LavaRapido = new Vector3(25f, -1392f, 29f);

        // No jogo, a missão falha com a moto a 500 metros, e quem dirige cai com qualquer batida.
        private const float MotoEscapouM = 500f;
        private const float BateuNaMotoM = 45f;
        private const float VelocidadeDaFuga = 25f;
        private const int PontosDaFuga = 60;
        private const float EntrePontosDaFugaM = 110f;

        private Coisa _lamar, _carro, _moto, _motoqueiro;
        private readonly List<Vector3> _garagens = new List<Vector3>();
        private readonly HashSet<int> _visitadas = new HashSet<int>();

        // Mais que os 6 segundos em que o mod desconfia de uma proteção travada.
        private const int AbrindoAGaragemMs = 9000;
        private int _garagemAbrindo = -1;
        private int _abrindoDesde;
        private bool _estragouAGaragem;
        private List<Coisa> _vagos = new List<Coisa>();

        public override void Montar()
        {
            Lugar(CasaDoFranklin.X, CasaDoFranklin.Y, CasaDoFranklin.Z, 250, "Forum Drive", "Grove Street", "CHAMH", "Strawberry");
            Lugar(LavaRapido.X, LavaRapido.Y, LavaRapido.Z, 120, "Strawberry Avenue", "Innocence Boulevard", "STRAW", "Strawberry");
            Lugar(Beco.X, Beco.Y, Beco.Z, 200, "Magellan Avenue", "Aguja Street", "BEACH", "Vespucci Beach");
            Lugar(-600, -1500, 15, 2000, "Rua de Los Santos", null, "LOSS", "Los Santos");
            M.Eu = M.CriarPessoa(PedHash.Franklin, CasaDoFranklin, 90, "Franklin", Lado.Jogador);
            _lamar = M.CriarPessoa(PedHash.LamarDavis, CasaDoFranklin + V(2, 0, 0), 90, "Lamar", Lado.Amigo);
            _lamar.Vida = 400;
            _carro = M.CriarVeiculo(VehicleHash.Buffalo, CasaDoFranklin + V(0, 6, 0), 90, "Buffalo do Franklin");
            _carro.DaMissao = true;
        }

        public override List<Etapa> Etapas() => new List<Etapa>
        {
            new Etapa
            {
                Nome = "Cena de abertura",
                Cena = true,
                NomeDaCena = "armenian_2_int",
                Falas = { "Lamar: O Simeon quer uma moto de volta, lá em Vespucci.", "Franklin: Então bora." },
                AoComecar = () => { M.Entrar(M.Eu, _carro); M.Entrar(_lamar, _carro, 0); },
            },
            new Etapa
            {
                Nome = "Ir até Vespucci",
                Objetivo = "Vá até ~y~Vespucci~s~.",
                AoComecar = () => M.Marcar(Beco, BlipColor.Yellow),
                Concluida = () => Perto(M.Eu, Beco, 15f),
                Falha = () => _carro.Morta ? "O carro foi destruído." : _lamar.Morta ? "O Lamar morreu." : null,
                Pular = () => { _carro.Posicao = Beco; _carro.Velocidade = Vector3.Zero; },
                LimiteMs = 300000,
            },
            new Etapa
            {
                Nome = "Procurar a moto nas garagens",
                Falas = { "Lamar: É uma dessas garagens aí." },
                Objetivo = "Procure nas ~y~garagens~s~.",
                AoComecar = () =>
                {
                    if (M.Eu.Veiculo != null) M.Sair(M.Eu);
                    if (_lamar.Veiculo != null) M.Sair(_lamar);
                    _garagens.Clear();
                    _visitadas.Clear();
                    _garagemAbrindo = -1;
                    _estragouAGaragem = false;
                    _garagens.Add(Beco + V(-12, 18, 0));
                    _garagens.Add(Beco + V(0, 24, 0));
                    _garagens.Add(Beco + V(12, 18, 0));
                    foreach (Vector3 g in _garagens) M.Marcar(g, BlipColor.Yellow);
                },
                Concluida = () =>
                {
                    if (_garagemAbrindo >= 0)
                    {
                        // O jogo segura o Franklin enquanto a porta abre. Mexer nele aqui trava a missão.
                        if (M.AcabouDeApertar(Control.Cover)) _estragouAGaragem = true;
                        if (_estragouAGaragem || Tempo.Agora - _abrindoDesde < AbrindoAGaragemMs) return false;
                        int i = _garagemAbrindo;
                        _garagemAbrindo = -1;
                        M.JogoNoControle = false;
                        _visitadas.Add(i);
                        M.Contar($"o jogador olhou a garagem {i + 1}: a moto não está lá.");
                        foreach (Blip b in M.Marcadores.Where(b => M.PosicaoDe(b).DistanceTo(_garagens[i]) < 0.1f).ToList()) M.RemoverMarcador(b);
                    }

                    for (int i = 0; i < _garagens.Count; i++)
                    {
                        if (_visitadas.Contains(i) || !Perto(M.Eu, _garagens[i], 2.5f)) continue;
                        _garagemAbrindo = i;
                        _abrindoDesde = Tempo.Agora;
                        M.JogoNoControle = true;
                        break;
                    }
                    return _visitadas.Count == _garagens.Count;
                },
                Pular = () => { M.JogoNoControle = false; for (int i = 0; i < 3; i++) _visitadas.Add(i); },
            },
            new Etapa
            {
                Nome = "Tiroteio com os Vagos",
                Falas = { "Lamar: Emboscada! Pega essa pistola, F!" },
                Objetivo = "Mate os ~r~Vagos~s~.",
                AoComecar = () =>
                {
                    M.Eu.Arma = (uint)WeaponHash.Pistol;
                    M.Eu.Municao = 120;
                    _vagos = new List<Coisa>();
                    PedHash[] modelos = { PedHash.MexGoon01GMY, PedHash.MexGoon02GMY, PedHash.MexGoon03GMY };
                    Vector3[] lugares = { V(-15, 30, 0), V(-8, 36, 0), V(0, 40, 0), V(8, 36, 0), V(15, 30, 0), V(-20, 22, 0), V(22, 25, 0), V(4, 50, 0) };
                    for (int i = 0; i < lugares.Length; i++)
                        _vagos.Add(Inimigo(modelos[i % 3], Beco + lugares[i], "Vago " + (i + 1), 1.2f));
                    foreach (Coisa c in _vagos) M.Marcar(c, BlipColor.Red);
                },
                Concluida = () => _vagos.All(c => c.Morta),
                Falha = () => _lamar.Morta ? "O Lamar morreu." : null,
                Pular = () => { foreach (Coisa c in _vagos) c.Vida = 0; },
            },
            new Etapa
            {
                Nome = "Pegar a moto de quem foge",
                Falas = { "Lamar: Ali, a moto! Pega ele!" },
                Objetivo = "Pegue a ~b~moto~s~.",
                AoComecar = () =>
                {
                    _moto = M.CriarVeiculo(VehicleHash.Sanchez, Beco + V(0, 60, 0), 0, "moto Sanchez");
                    _moto.DaMissao = true;
                    _motoqueiro = M.CriarPessoa(PedHash.MexGoon01GMY, _moto.Posicao, 0, "motoqueiro", Lado.Neutro);
                    M.Entrar(_motoqueiro, _moto);
                    _motoqueiro.Tarefa = new Rota
                    {
                        Nome = "fugir de moto",
                        Velocidade = VelocidadeDaFuga,
                        Pontos = Enumerable.Range(1, PontosDaFuga).Select(k => _moto.Posicao + V(0, k * EntrePontosDaFugaM, 0)).ToList(),
                    };
                    M.Marcar(_moto, BlipColor.Blue);
                },
                Concluida = () =>
                {
                    bool bateu = _motoqueiro.Veiculo == _moto && M.Eu.Veiculo != null && M.Eu.Veiculo != _moto && Perto(M.Eu, _moto.Onde, BateuNaMotoM);
                    if (bateu)
                    {
                        M.Sair(_motoqueiro);
                        _motoqueiro.Vida = 0;
                        _moto.Velocidade = Vector3.Zero;
                        M.Contar("o carro do jogador derrubou o motoqueiro.");
                    }
                    return NoVeiculo(_moto);
                },
                Falha = () => _moto.Morta ? "A moto foi destruída." : Perto(M.Eu, _moto.Onde, MotoEscapouM) ? null : "O motoqueiro escapou.",
                Pular = () => M.Entrar(M.Eu, _moto),
            },
            new Etapa
            {
                Nome = "Levar a moto pro lava-rápido",
                Objetivo = "Leve a moto até o ~y~lava-rápido~s~.",
                AoComecar = () => M.Marcar(LavaRapido, BlipColor.Yellow),
                Concluida = () => M.Eu.Veiculo == _moto && Perto(M.Eu, LavaRapido, 10f),
                Falha = () => _moto.Morta ? "A moto foi destruída." : null,
                Pular = () => { M.Entrar(M.Eu, _moto); _moto.Posicao = LavaRapido; },
                LimiteMs = 300000,
            },
        };
    }
}

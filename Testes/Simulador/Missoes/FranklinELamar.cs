using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace Simulador
{
    /// <summary>Franklin and Lamar: escolher o carro, a corrida atrás do Lamar, despistar a polícia e levar o carro.</summary>
    public sealed class FranklinELamar : Missao
    {
        public override string Nome => "Franklin and Lamar (a corrida e levar o carro)";

        public override string Simplificacoes =>
            "sem ruas: o Lamar e o piloto andam em linha reta entre pontos; a corrida não tem atalho pelo estúdio, aliens nem pulos; " +
            "o Lamar espera quando o jogador fica pra trás (o elástico do jogo); a polícia some quando o jogador fica a mais de 250 m de onde ganhou as estrelas por 10 s; " +
            "estacionar ao lado do Lamar vale a até 7 m dele, parado.";

        private static readonly Vector3 Inicio = new Vector3(-1100f, -1000f, 2f);
        private static readonly Vector3 Estacionamento = new Vector3(5f, -670f, 16f);
        private static readonly Vector3 Concessionaria = new Vector3(-30f, -1080f, 26f);
        private static readonly Vector3 CasaDoFranklin = new Vector3(-14f, -1442f, 31f);

        private Coisa _lamar, _carroDoLamar, _rapid, _ninef, _meuCarro, _buffalo;
        private Vector3 _ondeGanhouEstrelas;
        private int _longeDesde = -1;

        public override void Montar()
        {
            Lugar(Inicio.X, Inicio.Y, Inicio.Z, 250, "Canals Boulevard", "Bay City Avenue", "CANNY", "Vespucci Canals");
            Lugar(-550, -850, 20, 450, "Rodovia Del Perro", null, "KOREAT", "Little Seoul");
            Lugar(Estacionamento.X, Estacionamento.Y, Estacionamento.Z, 250, "Vespucci Boulevard", "Elgin Avenue", "PBOX", "Pillbox Hill");
            Lugar(Concessionaria.X, Concessionaria.Y, Concessionaria.Z, 200, "Adam's Apple Boulevard", "Power Street", "PBOX", "Pillbox Hill");
            Lugar(CasaDoFranklin.X, CasaDoFranklin.Y, CasaDoFranklin.Z, 250, "Forum Drive", "Grove Street", "CHAMH", "Strawberry");
            Lugar(-400, -700, 20, 2000, "Rua de Los Santos", null, "LOSS", "Los Santos");
            M.Eu = M.CriarPessoa(PedHash.Franklin, Inicio, 0, "Franklin", Lado.Jogador);
            _lamar = M.CriarPessoa(PedHash.LamarDavis, Inicio + V(2, 1, 0), 0, "Lamar", Lado.Amigo);
            _lamar.Vida = 1000;
        }

        private List<Vector3> RotaDoLamar() => new List<Vector3>
        {
            Inicio + V(60, 120, 0), V(-800, -900, 10), V(-550, -850, 20), V(-300, -760, 30), V(-120, -700, 30), Estacionamento + V(4, 0, 0),
        };

        public override List<Etapa> Etapas() => new List<Etapa>
        {
            new Etapa
            {
                Nome = "Cena de abertura",
                Cena = true,
                NomeDaCena = "armenian_1_int",
                Falas = { "Lamar: Aí, F, hoje a gente pega dois carrões.", "Franklin: Só não me arruma problema, Lamar." },
                AoComecar = () =>
                {
                    _rapid = M.CriarVeiculo(VehicleHash.RapidGT, Inicio + V(-6, 12, 0), 0, "Rapid GT vermelho");
                    _ninef = M.CriarVeiculo(VehicleHash.Ninef, Inicio + V(6, 12, 0), 0, "9F branco");
                    _rapid.DaMissao = _ninef.DaMissao = true;
                },
            },
            new Etapa
            {
                Nome = "Escolher um dos carros",
                Objetivo = "Entre num dos ~b~carros~s~.",
                AoComecar = () => { M.Marcar(_rapid, BlipColor.Blue); M.Marcar(_ninef, BlipColor.Blue); },
                Concluida = () =>
                {
                    if (M.Eu.Veiculo != _rapid && M.Eu.Veiculo != _ninef) return false;
                    _meuCarro = M.Eu.Veiculo;
                    _carroDoLamar = _meuCarro == _rapid ? _ninef : _rapid;
                    M.Entrar(_lamar, _carroDoLamar);
                    return true;
                },
                Pular = () => { M.Entrar(M.Eu, _rapid); _meuCarro = _rapid; _carroDoLamar = _ninef; M.Entrar(_lamar, _ninef); },
            },
            new Etapa
            {
                Nome = "Seguir o Lamar (a corrida)",
                Falas = { "Lamar: Aposto que eu chego primeiro na concessionária!" },
                Objetivo = "Siga o ~b~Lamar~s~.",
                AoComecar = () =>
                {
                    if (_lamar.Veiculo == null) M.Entrar(_lamar, _carroDoLamar);
                    _lamar.Tarefa = new Rota { Pontos = RotaDoLamar(), Velocidade = 28f, EsperaPeloJogador = 120f, Nome = "corrida do Lamar" };
                    M.Marcar(_lamar, BlipColor.Blue);
                },
                Concluida = () => _lamar.Tarefa == null && Perto(M.Eu, Estacionamento, 60f),
                Falha = () =>
                {
                    if (_meuCarro.Morta) return "O carro foi destruído.";
                    return _lamar.Onde.DistanceTo2D(M.Eu.Onde) > 300f ? "O Lamar ficou longe demais." : null;
                },
                Pular = () => { _lamar.Tarefa = null; _carroDoLamar.Posicao = Estacionamento + V(4, 0, 0); M.Entrar(M.Eu, _meuCarro); _meuCarro.Posicao = Estacionamento + V(-30, 0, 0); },
                LimiteMs = 360000,
            },
            new Etapa
            {
                Nome = "Estacionar ao lado do Lamar",
                Objetivo = "Estacione ao lado do ~y~Lamar~s~.",
                AoComecar = () => M.Marcar(Estacionamento, BlipColor.Yellow),
                Concluida = () => M.Eu.Veiculo != null && Perto(M.Eu, Estacionamento, 7f) && M.Eu.Veiculo.Velocidade2D < 1f,
                Pular = () => { _meuCarro.Posicao = Estacionamento; _meuCarro.Velocidade = Vector3.Zero; },
            },
            new Etapa
            {
                Nome = "Despistar a polícia",
                Falas = { "Lamar: Sujou, mano! Os porcos!", "Lamar: Cada um pra um lado!" },
                Objetivo = "Despiste a polícia.",
                AoComecar = () =>
                {
                    M.Procurado = 2;
                    _ondeGanhouEstrelas = M.Eu.Onde;
                    _longeDesde = -1;
                    _lamar.Tarefa = new Dirigir { Alvo = Estacionamento + V(800, 0, 0), Velocidade = 30, Nome = "Lamar foge" };
                    var viatura = M.CriarVeiculo(VehicleHash.Police3, M.Eu.Onde + V(0, -60, 0), 0, "viatura");
                    var policial = M.CriarPessoa(PedHash.Cop01SMY, viatura.Posicao, 0, "policial na viatura", Lado.Policia);
                    M.Entrar(policial, viatura);
                    policial.Tarefa = new Perseguir { Alvo = M.Eu, Velocidade = 22f, Distancia = 15f, Nome = "polícia persegue" };
                    M.Marcar(viatura, BlipColor.Red);
                },
                Concluida = () =>
                {
                    bool longe = M.Eu.Onde.DistanceTo2D(_ondeGanhouEstrelas) > 250f;
                    if (!longe) { _longeDesde = -1; return false; }
                    if (_longeDesde < 0) _longeDesde = Tempo.Agora;
                    if (Tempo.Agora - _longeDesde < 10000) return false;
                    M.Procurado = 0;
                    foreach (Coisa c in M.Pessoas.Where(p => p.Lado == Lado.Policia).ToList()) M.Apagar(c);
                    foreach (Coisa v in M.Veiculos.Where(v => v.Rotulo == "viatura").ToList()) M.Apagar(v);
                    return true;
                },
                Falha = () => _meuCarro.Morta ? "O carro foi destruído." : null,
                Pular = () => { M.Procurado = 0; _meuCarro.Posicao = _ondeGanhouEstrelas + V(300, 0, 0); },
                LimiteMs = 240000,
            },
            new Etapa
            {
                Nome = "Levar o carro pra concessionária",
                Objetivo = "Leve o carro de volta pra ~y~concessionária~s~.",
                AoComecar = () => M.Marcar(Concessionaria, BlipColor.Yellow),
                Concluida = () => M.Eu.Veiculo == _meuCarro && Perto(M.Eu, Concessionaria, 8f) && _meuCarro.Velocidade2D < 1.5f,
                Falha = () => _meuCarro.Morta ? "O carro foi destruído." : null,
                Pular = () => { M.Entrar(M.Eu, _meuCarro); _meuCarro.Posicao = Concessionaria; _meuCarro.Velocidade = Vector3.Zero; },
                LimiteMs = 300000,
            },
            new Etapa
            {
                Nome = "Entrar no carro do Franklin",
                Falas = { "Simeon: Bom trabalho. Agora some daqui." },
                Objetivo = "Entre no ~b~seu carro~s~.",
                AoComecar = () =>
                {
                    if (M.Eu.Veiculo != null) M.Sair(M.Eu);
                    _buffalo = M.CriarVeiculo(VehicleHash.Buffalo, Concessionaria + V(15, -10, 0), 180, "Buffalo do Franklin");
                    M.Marcar(_buffalo, BlipColor.Blue);
                },
                Concluida = () => NoVeiculo(_buffalo),
                Pular = () => M.Entrar(M.Eu, _buffalo),
            },
            new Etapa
            {
                Nome = "Ir pra casa do Franklin",
                Objetivo = "Vá pra ~y~casa do Franklin~s~.",
                AoComecar = () => M.Marcar(CasaDoFranklin, BlipColor.Yellow),
                Concluida = () => Perto(M.Eu, CasaDoFranklin, 10f),
                Pular = () => { if (M.Eu.Veiculo != null) M.Eu.Veiculo.Posicao = CasaDoFranklin; else M.Eu.Posicao = CasaDoFranklin; },
                LimiteMs = 300000,
            },
        };
    }
}

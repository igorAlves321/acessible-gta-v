using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Avisa quando uma área restrita (Fort Zancudo, penitenciária) aparece perto,
    /// e quando você entra ou sai dela. O aviso de perto vem antes, pra dar tempo
    /// de desviar.
    /// A área é a zona do próprio jogo (GET_NAME_OF_ZONE), conferida no ponto
    /// onde você está e em anéis de pontos em volta, de 100 em 100 metros.
    /// </summary>
    internal sealed class AvisoDeAreaRestrita
    {
        /// <summary>
        /// Códigos de zona do jogo das áreas restritas. O aeroporto (AIRP) fica de
        /// fora: a zona dele cobre também o terminal e o estacionamento, e os voos do
        /// mod pousam lá.
        /// </summary>
        private static readonly HashSet<string> ZonasRestritas = new HashSet<string>
        {
            "ARMYB",  // Fort Zancudo
            "JAIL",   // Penitenciária de Bolingbroke
        };

        /// <summary>A pé, ou parado no veículo, o aviso de perto vem a essa distância. É também o passo entre os anéis de pontos.</summary>
        private const float AlcanceMinimoM = 100f;

        /// <summary>Andando rápido, o alcance cresce pra o aviso vir uns tantos segundos antes de chegar.</summary>
        private const float SegundosDeAntecedencia = 15f;

        /// <summary>
        /// Até num avião rápido, mais longe que isso a área ainda não muda o que
        /// fazer. Quem se afasta mais que isso pode ouvir o aviso de novo ao voltar.
        /// </summary>
        private const float AlcanceMaximoM = 800f;

        /// <summary>
        /// Pra saber se a área avisada ficou pra trás, anéis mais espaçados bastam: as
        /// áreas têm centenas de metros, e errar só faz o aviso vir de novo.
        /// </summary>
        private const float PassoDoAnelDeLiberarM = 200f;

        /// <summary>Um ponto a cada 45 graus, o mesmo passo dos pontos cardeais falados.</summary>
        private const int PontosPorAnel = 8;

        /// <summary>São até umas 100 leituras de zona a cada checagem: uma por segundo basta, com o aviso vindo uns 15 segundos antes.</summary>
        private const int IntervaloDaChecagemMs = 1000;

        /// <summary>Andando na divisa, o ponto onde você está entra e sai da área. A leitura nova precisa durar isso.</summary>
        private const int DuracaoDaEntradaMs = 2000;

        private readonly Intervalo _checagem = new Intervalo(IntervaloDaChecagemMs);
        private readonly MudancaEstavel<string> _dentro = new MudancaEstavel<string>(DuracaoDaEntradaMs);

        /// <summary>A área já avisada como perto, ou em que você está. Null depois de se afastar dela.</summary>
        private string _jaAvisada;

        /// <summary>Lê mesmo com o aviso desligado, pra que ligar não fale a área em que você já estava.</summary>
        public void Atualizar(Ped eu, int agora, bool avisar)
        {
            if (!_checagem.Passou(agora))
                return;

            Entity corpo = Corpo.De(eu);
            Vector3 aqui = corpo.Position;
            string dentro = Restrita(ModPrincipal.CodigoDaZona(aqui));
            if (_dentro.Mudou(dentro, agora) && avisar)
                FalarEntradaOuSaida(dentro);

            // Dentro, ela já foi avisada: ao sair, ela continua perto e não é avisada de novo.
            if (dentro != null)
            {
                _jaAvisada = dentro;
                return;
            }

            if (_jaAvisada != null && !AindaPerto(_jaAvisada, aqui))
                _jaAvisada = null;

            AreaPerto area = AreaMaisPerto(aqui, Alcance(corpo.Speed));
            if (area.Codigo == null || area.Codigo == _jaAvisada)
                return;

            _jaAvisada = area.Codigo;
            if (avisar)
                FalarAreaPerto(area, aqui);
        }

        /// <summary>Morte, prisão e troca de personagem: a próxima leitura é só guardada, e a área pode ser avisada de novo.</summary>
        public void Esquecer()
        {
            _dentro.Esquecer();
            _jaAvisada = null;
        }

        private static void FalarEntradaOuSaida(string dentro)
        {
            if (dentro != null)
                Fala.Pedir(Texto.De("Entrou em área restrita: {0}.", ModPrincipal.NomeDaZona(dentro)), PrioridadeDaFala.Critica);
            else
                Fala.Pedir(Texto.De("Saiu da área restrita."));
        }

        private static void FalarAreaPerto(AreaPerto area, Vector3 aqui)
        {
            Fala.Pedir(Texto.De("{0}, área restrita, {1}, a menos de {2}.",
                ModPrincipal.NomeDaZona(area.Codigo), Bussola.Direcao(area.Ponto - aqui),
                TextoDeDistancia.MetrosRedondos(area.Distancia)));
        }

        private static float Alcance(float velocidade) =>
            Numeros.Limitar(velocidade * SegundosDeAntecedencia, AlcanceMinimoM, AlcanceMaximoM);

        /// <summary>A área restrita no ponto mais perto, até o alcance, ou uma vazia se não houver.</summary>
        private static AreaPerto AreaMaisPerto(Vector3 aqui, float alcance)
        {
            // Os pontos vêm do anel de dentro pro de fora: o primeiro achado é o mais perto.
            foreach (Vector3 ponto in Aneis(aqui, AlcanceMinimoM, alcance))
            {
                string codigo = Restrita(ModPrincipal.CodigoDaZona(ponto));
                if (codigo != null)
                    return new AreaPerto(codigo, ponto, Geometria.Distancia2D(aqui, ponto));
            }

            return default;
        }

        /// <summary>A área ainda aparece em algum ponto até o alcance máximo.</summary>
        private static bool AindaPerto(string codigo, Vector3 aqui) =>
            Aneis(aqui, PassoDoAnelDeLiberarM, AlcanceMaximoM).Any(ponto => ModPrincipal.CodigoDaZona(ponto) == codigo);

        /// <summary>Os anéis de pontos em volta, sem o centro: ele já foi conferido como "dentro".</summary>
        private static IEnumerable<Vector3> Aneis(Vector3 aqui, float passo, float alcance) =>
            Geometria.PontosEmVolta(aqui, passo, alcance, PontosPorAnel).Skip(1);

        private static string Restrita(string codigo) => codigo != null && ZonasRestritas.Contains(codigo) ? codigo : null;

        private struct AreaPerto
        {
            public readonly string Codigo;
            public readonly Vector3 Ponto;
            public readonly float Distancia;

            public AreaPerto(string codigo, Vector3 ponto, float distancia)
            {
                Codigo = codigo;
                Ponto = ponto;
                Distancia = distancia;
            }
        }
    }
}

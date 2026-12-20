using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Avisa quando uma área restrita (aeroporto, Fort Zancudo, penitenciária)
    /// aparece perto, e quando você entra ou sai dela. Quem entra ganha estrelas
    /// ou leva tiro; o aviso de perto vem antes, pra dar tempo de desviar.
    /// A área é a zona do próprio jogo (GET_NAME_OF_ZONE), conferida no ponto
    /// onde você está e em anéis de pontos em volta, de 100 em 100 metros.
    /// </summary>
    internal sealed class AvisoDeAreaRestrita
    {
        /// <summary>Códigos de zona do jogo das áreas onde entrar sem permissão chama a polícia ou o exército.</summary>
        private static readonly HashSet<string> ZonasRestritas = new HashSet<string>
        {
            "AIRP",   // Aeroporto Internacional de Los Santos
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

        /// <summary>Um ponto a cada 45 graus, o mesmo passo dos pontos cardeais falados.</summary>
        private const int PontosPorAnel = 8;

        /// <summary>São até 65 pontos a cada checagem: uma por segundo basta pra quem chega a 200 km/h com 800 metros de folga.</summary>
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

            AreaPerto area = AreaMaisPerto(aqui);
            if (area.Codigo == null)
                _jaAvisada = null;
            else if (area.Codigo != _jaAvisada && area.Distancia <= Alcance(corpo.Speed))
            {
                _jaAvisada = area.Codigo;
                if (avisar)
                    FalarAreaPerto(area, aqui);
            }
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
            Fala.Pedir(Texto.De("Área restrita {0}, a menos de {1}: {2}.",
                Bussola.Direcao(area.Ponto - aqui), TextoDeDistancia.MetrosRedondos(area.Distancia),
                ModPrincipal.NomeDaZona(area.Codigo)));
        }

        private static float Alcance(float velocidade) =>
            Numeros.Limitar(velocidade * SegundosDeAntecedencia, AlcanceMinimoM, AlcanceMaximoM);

        /// <summary>A área restrita no ponto mais perto, até o alcance máximo, ou uma vazia se não houver.</summary>
        private static AreaPerto AreaMaisPerto(Vector3 aqui)
        {
            // Os pontos vêm do anel de dentro pro de fora: o primeiro achado é o mais perto.
            foreach (Vector3 ponto in Geometria.PontosEmVolta(aqui, AlcanceMinimoM, AlcanceMaximoM, PontosPorAnel))
            {
                string codigo = Restrita(ModPrincipal.CodigoDaZona(ponto));
                if (codigo != null)
                    return new AreaPerto(codigo, ponto, Geometria.Distancia2D(aqui, ponto));
            }

            return default;
        }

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

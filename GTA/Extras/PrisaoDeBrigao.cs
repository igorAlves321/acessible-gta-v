using System;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Um policial da rua tentando prender um brigão do tumulto, um de cada vez. O
    /// brigão sai da briga antes, pra a ordem do policial não disputar com a do mod.
    /// A ordem de prender, dada a quem não é o jogador, pode nunca chegar às algemas:
    /// por isso o começo só diz que a polícia abordou, e "preso" só vem com algema.
    /// </summary>
    public sealed class PrisaoDeBrigao
    {
        private const float AlcanceDoPolicial = 60f;

        /// <summary>Sem algemas nesse tempo, a prisão não vai acontecer.</summary>
        private const int TempoMaximoMs = 30000;

        private readonly Func<Ped, string> _descrever;
        private Ped _policial;
        private Ped _brigao;
        private int _comecouEm;

        /// <param name="descrever">Quem é a pessoa e onde está.</param>
        public PrisaoDeBrigao(Func<Ped, string> descrever)
        {
            _descrever = descrever;
        }

        public bool Acontecendo => _policial != null;

        /// <summary>Acha um policial a pé, de fora do tumulto, e o brigão mais perto dele. False se não tem.</summary>
        public bool Comecar(Ped jogador, BrigasDeRua brigas, int agora)
        {
            Ped policial = PolicialLivre(jogador, brigas);
            Ped brigao = policial == null ? null : BrigaoMaisPerto(policial, brigas);
            if (brigao == null)
                return false;

            brigas.Tirar(brigao);
            _policial = policial;
            _brigao = brigao;
            _comecouEm = agora;

            // Tiro, grito e briga ao lado fariam o policial largar a ordem pra reagir; bloqueado,
            // ele segue até o fim ou até o tempo acabar. Soltar devolve.
            policial.BlockPermanentEvents = true;

            // Pede ao jogo pra não apagar a ordem quando o mod largar o policial (recarregar o
            // mod com F11, por exemplo). Não segura o policial na prisão: isso é a linha de cima.
            Function.Call(Hash.SET_PED_KEEP_TASK, policial, true);
            Function.Call(Hash.TASK_ARREST_PED, policial, brigao);
            return true;
        }

        /// <summary>"Polícia abordando um brigão: Homem, 20 metros, à direita."</summary>
        public string Descrever() => Texto.De("Polícia abordando um brigão: {0}.", _descrever(_brigao));

        /// <summary>Confere como a prisão está. Devolve o que falar quando ela acaba, ou null.</summary>
        public string Acompanhar(int agora)
        {
            if (!Acontecendo)
                return null;

            if (!_brigao.Exists() || !_policial.Exists() || _policial.IsDead)
            {
                Soltar();
                return Desistiu();
            }

            if (_brigao.IsDead)
            {
                Soltar();
                return Texto.De("O brigão que a polícia ia prender morreu.");
            }

            if (Function.Call<bool>(Hash.IS_PED_CUFFED, _brigao))
            {
                Soltar();
                return Texto.De("Brigão preso.");
            }

            if (agora - _comecouEm <= TempoMaximoMs)
                return null;

            Log.Info("Tumulto: a prisão de um brigão não aconteceu a tempo.");
            Cancelar();
            return Desistiu();
        }

        /// <summary>Quem ouviu "abordando um brigão" precisa saber que não deu.</summary>
        private static string Desistiu() => Texto.De("A polícia desistiu da prisão.");

        /// <summary>Tira a ordem do policial e esquece a prisão, sem falar.</summary>
        public void Cancelar()
        {
            if (Acontecendo && _policial.Exists() && !_policial.IsDead)
                _policial.Task.ClearAll();
            Soltar();
        }

        /// <summary>Devolve o policial ao jogo, que volta a decidir o que ele faz, e esquece a prisão.</summary>
        private void Soltar()
        {
            if (_policial != null && _policial.Exists())
            {
                _policial.BlockPermanentEvents = false;
                Function.Call(Hash.SET_PED_KEEP_TASK, _policial, false);
            }
            _policial = null;
            _brigao = null;
        }

        private static Ped PolicialLivre(Ped jogador, BrigasDeRua brigas)
        {
            foreach (Ped pessoa in World.GetNearbyPeds(jogador, AlcanceDoPolicial))
            {
                // Policial de missão, de outro script ou do grupo do jogador tem dono: não é o mod que manda nele.
                if (pessoa.Exists() && !pessoa.IsDead && !pessoa.IsInjured && pessoa.IsHuman
                    && !pessoa.IsPersistent && !pessoa.IsInGroup
                    && !pessoa.IsInVehicle() && Pessoas.EhDaLei(pessoa) && !brigas.EstaNumaBriga(pessoa)
                    && !pessoa.IsInCombatAgainst(jogador))
                    return pessoa;
            }

            return null;
        }

        private static Ped BrigaoMaisPerto(Ped policial, BrigasDeRua brigas)
        {
            Ped melhor = null;
            float menor = float.MaxValue;
            foreach (Briga briga in brigas.Acontecendo)
            {
                foreach (Ped pessoa in new[] { briga.Um, briga.Outro })
                {
                    // Policial que entrou no tumulto como brigão não é preso pelo colega.
                    if (pessoa.IsDead || Pessoas.EhDaLei(pessoa))
                        continue;

                    float distancia = pessoa.Position.DistanceTo(policial.Position);
                    if (distancia < menor)
                    {
                        menor = distancia;
                        melhor = pessoa;
                    }
                }
            }

            return melhor;
        }
    }
}

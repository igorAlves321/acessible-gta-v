using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Enquanto o tumulto dura, presta atenção em quem dispara por perto. Cada
    /// disparo vira estalos no lado do fone em que a pessoa está e, de tempos em
    /// tempos, uma fala com quem é e a que distância: o jogador decide pra onde
    /// sair sem depender de enxergar a arma. Também avisa quem saca arma de fogo
    /// perto, antes do primeiro tiro.
    /// </summary>
    public sealed class TirosNoTumulto
    {
        private const float Alcance = 60f;

        /// <summary>Mais perto que isso, o aviso corta o que estiver sendo falado.</summary>
        private const float TiroPerigoso = 25f;

        /// <summary>Arma sacada até essa distância, em metros, é avisada antes do tiro.</summary>
        private const float ArmaSacadaPerto = 25f;

        // A lista de quem tem arma de fogo na mão é cara; conferir se alguém da lista atira, não.
        private const int IntervaloDaListaMs = 1000;
        private const int IntervaloEntreFalasMs = 4000;
        private const int IntervaloEntreEstalosMs = 250;

        private const int EstalosPorTiro = 2;
        private const float SegundosEntreEstalos = 0.07f;

        // Agudo e caindo rápido, pra não ser confundido com os estalos graves do fogo.
        private const float NotaDoEstaloHz = 1800f;
        private const float NotaFinalDoEstaloHz = 700f;
        private const float DuracaoDoEstaloSegundos = 0.025f;

        private readonly Func<Ped, string> _descrever;
        private readonly Intervalo _lista = new Intervalo(IntervaloDaListaMs);
        private readonly Intervalo _fala = new Intervalo(IntervaloEntreFalasMs);
        private readonly Intervalo _estalo = new Intervalo(IntervaloEntreEstalosMs);
        private List<Ped> _armados = new List<Ped>();

        /// <summary>Quem já foi visto armado: sacar de novo, guardar e sacar, não é novidade.</summary>
        private readonly HashSet<int> _jaVistosArmados = new HashSet<int>();

        // Quem já estava armado quando o tumulto começou não "sacou" nada: a primeira olhada só anota.
        private bool _olhou;

        /// <param name="descrever">Quem é a pessoa e onde está ("Policial, 20 metros, à esquerda").</param>
        public TirosNoTumulto(Func<Ped, string> descrever)
        {
            _descrever = descrever;
        }

        /// <summary>Chamado a cada tick com o tumulto ligado: um tiro dura poucos frames.</summary>
        /// <param name="volume">Dos estalos, de 0 a 1. Zero deixa só a fala.</param>
        /// <param name="policiaDoTumulto">
        /// A polícia veio pelo tumulto, e não atrás do jogador: policial sacando arma é ela
        /// fazendo o serviço, e não vira aviso de arma sacada. Os tiros continuam avisados.
        /// </param>
        public void Tick(Ped jogador, float volume, bool policiaDoTumulto, int agora)
        {
            if (_lista.Passou(agora))
            {
                _armados = Armados(jogador);
                AvisarArmaSacada(jogador, policiaDoTumulto);
            }

            Ped atirador = _armados.Find(p => p.Exists() && !p.IsDead && p.IsShooting);
            if (atirador == null)
                return;

            if (volume > 0f && _estalo.Passou(agora))
                TocarEstalos(jogador, atirador, volume);

            if (_fala.Passou(agora))
                Avisar(jogador, atirador);
        }

        /// <summary>Quantos estão com arma de fogo na mão por perto, na última olhada.</summary>
        public int QuantosArmados => _armados.Count(p => p.Exists() && !p.IsDead);

        public void Zerar()
        {
            _armados.Clear();
            _jaVistosArmados.Clear();
            _olhou = false;
        }

        /// <summary>Fala o mais perto de quem acabou de aparecer armado perto; os outros novos perto só ficam anotados.</summary>
        private void AvisarArmaSacada(Ped jogador, bool policiaDoTumulto)
        {
            if (!_olhou)
            {
                _olhou = true;
                foreach (Ped pessoa in _armados)
                    _jaVistosArmados.Add(pessoa.Handle);
                return;
            }

            Ped maisPerto = null;
            float menor = ArmaSacadaPerto;
            foreach (Ped pessoa in _armados)
            {
                // Quem está longe fica pra quando chegar perto; quem já atira é avisado pelos tiros.
                float distancia = pessoa.Position.DistanceTo(jogador.Position);
                if (distancia > ArmaSacadaPerto || (policiaDoTumulto && Pessoas.EhDaLei(pessoa))
                    || !_jaVistosArmados.Add(pessoa.Handle) || pessoa.IsShooting)
                    continue;

                if (distancia <= menor)
                {
                    menor = distancia;
                    maisPerto = pessoa;
                }
            }

            if (maisPerto != null)
                Fala.Pedir(Texto.De("Alguém sacou arma: {0}.", _descrever(maisPerto)), PrioridadeDaFala.Critica);
        }

        private void Avisar(Ped jogador, Ped atirador)
        {
            bool perto = atirador.Position.DistanceTo(jogador.Position) <= TiroPerigoso;
            Fala.Pedir(Texto.De("Tiros: {0}.", _descrever(atirador)),
                perto ? PrioridadeDaFala.Critica : PrioridadeDaFala.Informativa);
        }

        /// <summary>Estalos agudos e secos, diferentes dos graves do fogo.</summary>
        private static void TocarEstalos(Ped jogador, Ped atirador, float volume)
        {
            Geometria.LadoDoAlvo(Corpo.De(jogador), atirador.Position, out _, out float direita);
            for (int i = 0; i < EstalosPorTiro; i++)
            {
                Tons.Tocar(new Tom
                {
                    Frequencia = NotaDoEstaloHz,
                    FrequenciaFinal = NotaFinalDoEstaloHz,
                    Duracao = DuracaoDoEstaloSegundos,
                    Volume = volume,
                    Lado = direita,
                    Atraso = i * SegundosEntreEstalos,
                    Onda = FormaDeOnda.DenteDeSerra,
                });
            }
        }

        /// <summary>Quem está com arma de fogo na mão por perto, menos você e o seu grupo.</summary>
        private static List<Ped> Armados(Ped jogador)
        {
            var armados = new List<Ped>();
            PedGroup grupoDoJogador = jogador.PedGroup;
            foreach (Ped pessoa in World.GetNearbyPeds(jogador, Alcance))
            {
                if (pessoa.Exists() && !pessoa.IsDead && pessoa != jogador && !EhDoGrupo(pessoa, grupoDoJogador)
                    && Armas.EhDeFogo(pessoa.Weapons.Current))
                    armados.Add(pessoa);
            }

            return armados;
        }

        /// <param name="grupoDoJogador">Null quando o jogo não deu grupo ao jogador: aí ninguém é do grupo dele.</param>
        private static bool EhDoGrupo(Ped pessoa, PedGroup grupoDoJogador)
        {
            if (grupoDoJogador == null || !pessoa.IsInGroup)
                return false;

            PedGroup grupoDaPessoa = pessoa.PedGroup;
            return grupoDaPessoa != null && grupoDaPessoa.Handle == grupoDoJogador.Handle;
        }
    }
}

using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Enquanto o tumulto dura, presta atenção em quem dispara por perto. Cada
    /// disparo vira estalos no lado do fone em que a pessoa está e, de tempos em
    /// tempos, uma fala com quem é e a que distância: o jogador decide pra onde
    /// sair sem depender de enxergar a arma.
    /// </summary>
    public sealed class TirosNoTumulto
    {
        private const float Alcance = 60f;

        /// <summary>Mais perto que isso, o aviso corta o que estiver sendo falado.</summary>
        private const float TiroPerigoso = 25f;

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

        /// <param name="descrever">Quem é a pessoa e onde está ("Policial, 20 metros, à esquerda").</param>
        public TirosNoTumulto(Func<Ped, string> descrever)
        {
            _descrever = descrever;
        }

        /// <summary>Chamado a cada tick com o tumulto ligado: um tiro dura poucos frames.</summary>
        /// <param name="volume">Dos estalos, de 0 a 1. Zero deixa só a fala.</param>
        public void Tick(Ped jogador, float volume, int agora)
        {
            if (_lista.Passou(agora))
                _armados = Armados(jogador);

            Ped atirador = _armados.Find(p => p.Exists() && !p.IsDead && p.IsShooting);
            if (atirador == null)
                return;

            if (volume > 0f && _estalo.Passou(agora))
                TocarEstalos(jogador, atirador, volume);

            if (_fala.Passou(agora))
                Avisar(jogador, atirador);
        }

        public void Zerar() => _armados.Clear();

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
            foreach (Ped pessoa in World.GetNearbyPeds(jogador, Alcance))
            {
                if (pessoa.Exists() && !pessoa.IsDead && pessoa != jogador && !EhDoGrupo(pessoa, jogador)
                    && Armas.EhDeFogo(pessoa.Weapons.Current))
                    armados.Add(pessoa);
            }

            return armados;
        }

        private static bool EhDoGrupo(Ped pessoa, Ped jogador)
        {
            // O jogador é o líder do próprio grupo, então ele sempre tem um.
            return pessoa.IsInGroup && pessoa.PedGroup.Handle == jogador.PedGroup.Handle;
        }
    }
}

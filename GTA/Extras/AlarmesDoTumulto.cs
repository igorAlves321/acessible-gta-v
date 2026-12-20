using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Durante o tumulto, dispara o alarme de carros parados por perto: o som da
    /// rua em confusão, que também diz pra que lado está a bagunça. Nunca em cima
    /// do jogador, poucos de cada vez, e no fim devolve o alarme de cada carro
    /// como ele era.
    /// </summary>
    public sealed class AlarmesDoTumulto
    {
        // O alarme é o som da rua em volta, não de quem está do lado do jogador: começa onde
        // terminam os xingamentos do tumulto (25 m), que já são o barulho de perto. E vai até
        // 70 m, que fica dentro dos 90 m em que as brigas são mantidas: o som sai de onde
        // a confusão ainda está.
        private const float DistanciaMinima = 25f;
        private const float DistanciaMaxima = 70f;

        /// <summary>Um alarme novo a cada tanto, no máximo.</summary>
        private const int IntervaloEntreAlarmesMs = 15000;

        /// <summary>Tocando ao mesmo tempo, no máximo. Mais que isso vira só barulho.</summary>
        private const int MaximoTocando = 3;

        /// <summary>Na fase do bate-boca ainda não tem por que disparar alarme.</summary>
        private const int FaseMinima = 1;

        private readonly Intervalo _proximo = new Intervalo(IntervaloEntreAlarmesMs);
        private readonly Random _sorte = new Random();

        /// <summary>Pelo handle: os carros que o mod fez tocar, e se o alarme deles estava armado antes.</summary>
        private readonly Dictionary<int, (Vehicle Carro, bool ArmadoAntes)> _disparados =
            new Dictionary<int, (Vehicle Carro, bool ArmadoAntes)>();

        /// <param name="fase">Índice da fase do tumulto.</param>
        public void Tick(Ped jogador, int fase, int agora)
        {
            if (fase < FaseMinima || !_proximo.Passou(agora) || Tocando() >= MaximoTocando)
                return;

            Vehicle carro = Escolher(jogador);
            if (carro == null)
                return;

            _disparados[carro.Handle] = (carro, carro.IsAlarmSet);
            carro.IsAlarmSet = true;
            carro.StartAlarm();
            Log.Info("Tumulto: alarme disparado num carro a "
                + (int)carro.Position.DistanceTo(jogador.Position) + " m. Tocando: " + carro.IsAlarmSounding + ".");
        }

        /// <summary>
        /// Devolve cada alarme como estava. Desarma antes, que é o jeito que o jogo
        /// dá de calar um alarme tocando (não há um native só pra parar).
        /// </summary>
        public void Desfazer()
        {
            foreach ((Vehicle carro, bool armadoAntes) in _disparados.Values)
            {
                if (!carro.Exists())
                    continue;

                carro.IsAlarmSet = false;
                carro.IsAlarmSet = armadoAntes;
            }

            _disparados.Clear();
        }

        private int Tocando() => _disparados.Values.Count(par => par.Carro.Exists() && par.Carro.IsAlarmSounding);

        /// <summary>
        /// Um carro parado, vazio, de rua e da rua (não de missão nem do jogador),
        /// na faixa de distância. Sorteado, pra o som não vir sempre do mesmo lado.
        /// </summary>
        private Vehicle Escolher(Ped jogador)
        {
            Vehicle ultimo = Game.Player.LastVehicle;
            int doJogador = ultimo != null && ultimo.Exists() ? ultimo.Handle : 0;
            List<Vehicle> parados = World.GetNearbyVehicles(jogador.Position, DistanciaMaxima)
                .Where(carro => carro != null && carro.Exists() && !carro.IsDead
                    && carro.Handle != doJogador
                    && !carro.IsPersistent
                    && !_disparados.ContainsKey(carro.Handle)
                    && carro.IsStopped
                    && carro.IsSeatFree(VehicleSeat.Driver)
                    && carro.ClassType != VehicleClass.Emergency
                    && Veiculos.EhDeRua(carro)
                    && carro.Position.DistanceTo(jogador.Position) >= DistanciaMinima)
                .ToList();

            return parados.Count == 0 ? null : parados[_sorte.Next(parados.Count)];
        }
    }
}

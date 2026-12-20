using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// A aeronave criada pra um voo e quem pilota: uma pessoa criada pelo mod ou o
    /// próprio jogador. Monta, põe o jogador a bordo e, no fim, apaga tudo. Com o
    /// jogador a bordo no ar, nunca apaga o piloto: só devolve os dois ao jogo,
    /// e o piloto continua a tarefa que tinha.
    /// </summary>
    internal sealed class TripulacaoDoVoo
    {
        /// <summary>Do lado da porta, longe o bastante da asa e das hélices.</summary>
        private const float FolgaAoDescer = 3f;

        private bool _jogadorPilota;
        private bool _manterTarefaDoJogador;

        public Vehicle Aeronave { get; private set; }

        /// <summary>Quem recebe as tarefas de voo. Pode ser o jogador.</summary>
        public Ped Piloto { get; private set; }

        public bool Existe => Aeronave != null && Aeronave.Exists();

        public bool JogadorABordo => Existe && Game.Player.Character.IsInVehicle(Aeronave);

        public bool NoAr => Existe && Aeronave.IsInAir;

        public bool JogadorPilota => _jogadorPilota;

        /// <summary>Quem pilota ainda está vivo e no banco do piloto.</summary>
        public bool PilotoNoControle => Existe && Piloto != null && Piloto.Exists() && !Piloto.IsDead
            && Aeronave.Driver == Piloto;

        /// <summary>Cria a aeronave e o piloto e põe o jogador a bordo. Os modelos já têm que estar carregados.</summary>
        /// <param name="modeloDoPiloto">Null quando é o jogador quem pilota.</param>
        public bool Montar(Model modeloDaAeronave, Model? modeloDoPiloto, Vector3 lugar, float heading)
        {
            Ped jogador = Game.Player.Character;
            Aeronave = World.CreateVehicle(modeloDaAeronave, lugar, heading);
            if (!Existe)
                return false;

            Aeronave.IsPersistent = true;
            Aeronave.IsEngineRunning = true;

            _jogadorPilota = modeloDoPiloto == null;
            if (_jogadorPilota)
            {
                Piloto = jogador;
                jogador.SetIntoVehicle(Aeronave, VehicleSeat.Driver);
                return true;
            }

            Piloto = World.CreatePed(modeloDoPiloto.Value, lugar);
            if (Piloto == null || !Piloto.Exists())
            {
                Desfazer();
                return false;
            }

            Piloto.IsPersistent = true;
            Piloto.BlockPermanentEvents = true;

            // Devolvido ao jogo no ar, ele continua voando em vez de largar o manche.
            Function.Call(Hash.SET_PED_KEEP_TASK, Piloto, true);
            Piloto.SetIntoVehicle(Aeronave, VehicleSeat.Driver);

            VehicleSeat banco = Veiculos.BancoDePassageiroLivre(Aeronave);
            if (banco == VehicleSeat.None)
            {
                Desfazer();
                return false;
            }

            jogador.SetIntoVehicle(Aeronave, banco);
            return true;
        }

        /// <summary>O piloto automático do mod assumiu o voo: o fim não pode tirar a tarefa que ele deu ao jogador.</summary>
        public void ManterTarefaDoJogador() => _manterTarefaDoJogador = true;

        /// <summary>
        /// Fim do voo. No ar com o jogador a bordo, só devolve ao jogo; se ele
        /// pilotava, a tarefa de voo sai dele e o controle volta. No chão com
        /// ele a bordo, tira ele antes de apagar. Sem ele, apaga.
        /// </summary>
        public void Desfazer()
        {
            Vehicle aeronave = Aeronave;
            Ped piloto = Piloto;
            bool jogadorPilota = _jogadorPilota;
            bool manterTarefa = _manterTarefaDoJogador;
            Aeronave = null;
            Piloto = null;
            _jogadorPilota = false;
            _manterTarefaDoJogador = false;

            bool existe = aeronave != null && aeronave.Exists();
            bool aBordo = existe && Game.Player.Character.IsInVehicle(aeronave);
            if (aBordo && aeronave.IsInAir)
            {
                Log.Info("Voo desfeito no ar com o jogador a bordo: aeronave e piloto devolvidos ao jogo.");
                if (jogadorPilota && !manterTarefa)
                    Game.Player.Character.Task.ClearAll();
                else if (!jogadorPilota && piloto != null && piloto.Exists())
                    piloto.MarkAsNoLongerNeeded();
                aeronave.MarkAsNoLongerNeeded();
                return;
            }

            if (aBordo)
                TirarJogador(aeronave);

            if (!jogadorPilota)
                Limpeza.Tentar("o piloto do voo", () => Descarte.PessoaCriada(piloto));
            Limpeza.Tentar("a aeronave do voo", () => Descarte.VeiculoCriado(aeronave));
        }

        /// <summary>Põe o jogador no chão, do lado da aeronave parada.</summary>
        private static void TirarJogador(Vehicle aeronave)
        {
            Ped jogador = Game.Player.Character;
            jogador.Task.ClearAllImmediately();
            Vector3 lado = Geometria.ADireitaDe(Geometria.DirecaoNoChao(aeronave.ForwardVector));
            jogador.Position = aeronave.Position - lado * (Veiculos.Largura(aeronave) / 2f + FolgaAoDescer);
        }
    }
}

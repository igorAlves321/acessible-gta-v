using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Apaga o fogo em volta do jogador e confere, um pouco depois, se apagou mesmo.</summary>
    public sealed class ApagadorDeFogo
    {
        private const float Raio = 30f;

        /// <summary>O jogo leva uns frames pra tirar as chamas.</summary>
        private const int EsperaPraConferirMs = 1000;

        // Motor e tanque vão até 1000. Com isso eles param de queimar, sem virar conserto.
        private const float SaudeSemFogo = 400f;

        private int? _conferirEm;

        public void Apagar()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            if (!TemFogo())
            {
                Fala.Pedir(Texto.De("Nenhum fogo em volta."));
                return;
            }

            ApagarTudo();
            _conferirEm = Game.GameTime + EsperaPraConferirMs;
        }

        /// <summary>Chamado a cada tick: fala o resultado quando dá pra confiar nele.</summary>
        public void Tick()
        {
            if (_conferirEm == null || Game.GameTime < _conferirEm)
                return;

            _conferirEm = null;
            Fala.Pedir(TemFogo() ? Texto.De("Ainda tem fogo: {0}.", MaisPerto()) : Texto.De("Fogo apagado."));
        }

        public void Desistir() => _conferirEm = null;

        /// <summary>Onde está o fogo, pro menu.</summary>
        public static string MaisPerto()
        {
            return NoCorpo()
                ?? LeitorDeFogo.Procurar(Corpo.De(Game.Player.Character), Raio)?.Descrever()
                ?? Texto.De("nenhum até {0}", TextoDeDistancia.Metros(Raio));
        }

        private static bool TemFogo()
        {
            return NoCorpo() != null || LeitorDeFogo.Procurar(Corpo.De(Game.Player.Character), Raio) != null;
        }

        /// <summary>"em você", "no seu veículo", ou null.</summary>
        private static string NoCorpo()
        {
            Ped eu = Game.Player.Character;
            if (eu.IsOnFire)
                return Texto.De("em você");

            Vehicle veiculo = Veiculos.AtualDe(eu);
            return veiculo != null && LeitorDeFogo.EstaEmChamas(veiculo) ? Texto.De("no seu veículo") : null;
        }

        private static void ApagarTudo()
        {
            Ped eu = Game.Player.Character;
            Vector3 aqui = eu.Position;

            foreach (Vehicle veiculo in World.GetNearbyVehicles(aqui, Raio))
            {
                if (veiculo.Exists() && LeitorDeFogo.EstaEmChamas(veiculo))
                    ApagarVeiculo(veiculo);
            }

            Function.Call(Hash.STOP_ENTITY_FIRE, eu);
            Function.Call(Hash.STOP_FIRE_IN_RANGE, aqui.X, aqui.Y, aqui.Z, Raio);
        }

        private static void ApagarVeiculo(Vehicle veiculo)
        {
            // Com o motor ou o tanque abaixo de zero, o fogo voltaria na hora.
            if (veiculo.EngineHealth < SaudeSemFogo)
                veiculo.EngineHealth = SaudeSemFogo;
            if (veiculo.PetrolTankHealth < SaudeSemFogo)
                veiculo.PetrolTankHealth = SaudeSemFogo;

            Function.Call(Hash.STOP_ENTITY_FIRE, veiculo);
        }
    }
}

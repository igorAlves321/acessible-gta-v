using GTA;

namespace GtaAcessivel
{
    /// <summary>Avisa fogo no jogador, no veículo dele e em volta.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaBuscaDeFogoMs = 400;
        private const int IntervaloDoTomDeFogoMs = 1500;

        /// <summary>Enquanto o jogador ou o veículo queima, o aviso volta nesse ritmo.</summary>
        private const int IntervaloDoFogoNoCorpoMs = 5000;

        private const int EstalosDoTomDeFogo = 3;
        private const float SegundosEntreEstalos = 0.09f;

        private readonly Intervalo _buscaDeFogo = new Intervalo(IntervaloDaBuscaDeFogoMs);
        private readonly Intervalo _tomDeFogo = new Intervalo(IntervaloDoTomDeFogoMs);
        private readonly Intervalo _fogoNoCorpo = new Intervalo(IntervaloDoFogoNoCorpoMs);
        private readonly VigiaDeFogo _vigiaDeFogo = new VigiaDeFogo();
        private string _queimando;

        private void TickAvisoDeFogo()
        {
            if (!_config.Extras.AvisarFogo || !PodeUsarRadarAgora() || MenuDePausaAberto)
            {
                _queimando = null;
                _vigiaDeFogo.Esquecer();
                return;
            }

            if (!_buscaDeFogo.Passou(Game.GameTime))
                return;

            // Queimando, o fogo mais perto é o próprio, e o lado não diz nada.
            if (!AvisarFogoNoCorpo(Game.Player.Character))
                AvisarFogoEmVolta(Corpo.De(Game.Player.Character));
        }

        /// <summary>Devolve true enquanto o jogador ou o veículo dele está em chamas.</summary>
        private bool AvisarFogoNoCorpo(Ped eu)
        {
            string queimando = OQueEstaQueimando(eu);
            bool mudou = queimando != _queimando;
            _queimando = queimando;

            if (queimando == null)
            {
                if (mudou)
                    Fala.Pedir(Texto.De("Você não está mais no fogo."));
                return false;
            }

            if (mudou || _fogoNoCorpo.Passou(Game.GameTime))
            {
                _fogoNoCorpo.Reiniciar(Game.GameTime);
                Fala.Pedir(queimando, PrioridadeDaFala.Critica);
            }

            return true;
        }

        private static string OQueEstaQueimando(Ped eu)
        {
            if (eu.IsOnFire)
                return Texto.De("Você está pegando fogo!");

            Vehicle veiculo = Veiculos.AtualDe(eu);
            return veiculo != null && LeitorDeFogo.EstaEmChamas(veiculo)
                ? Texto.De("Seu veículo está pegando fogo e pode explodir!")
                : null;
        }

        private void AvisarFogoEmVolta(Entity eu)
        {
            FogoAchado fogo = LeitorDeFogo.Procurar(eu, _config.Extras.RaioDoFogo);
            bool falar = _vigiaDeFogo.DeveFalar(fogo, Game.GameTime);
            if (fogo == null)
                return;

            bool muitoPerto = fogo.Distancia <= VigiaDeFogo.MuitoPerto;
            if (falar)
            {
                Fala.Pedir(fogo.Descrever() + ".",
                    muitoPerto || fogo.EhVeiculo ? PrioridadeDaFala.Critica : PrioridadeDaFala.Informativa);
            }

            if (falar || (muitoPerto && _tomDeFogo.Passou(Game.GameTime)))
            {
                _tomDeFogo.Reiniciar(Game.GameTime);
                TocarTomDeFogo(eu, fogo);
            }
        }

        /// <summary>Três estalos graves e ocos, do lado do fogo.</summary>
        private void TocarTomDeFogo(Entity eu, FogoAchado fogo)
        {
            float volume = Numeros.Limitar01(_config.Extras.VolumeDoTomDeFogo);
            if (volume <= 0f)
                return;

            Geometria.LadoDoAlvo(eu, fogo.Posicao, out _, out float direita);
            for (int i = 0; i < EstalosDoTomDeFogo; i++)
            {
                Tons.Tocar(new Tom
                {
                    Frequencia = 260f,
                    FrequenciaFinal = 180f,
                    Duracao = 0.04f,
                    Volume = volume,
                    Lado = direita,
                    Atraso = i * SegundosEntreEstalos,
                    Onda = FormaDeOnda.Quadrada,
                });
            }
        }
    }
}

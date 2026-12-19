using System;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O que é igual em helicóptero e avião: a altitude. O jogador escolhe a folga
    /// acima do ponto mais alto da rota, então nenhuma altitude que ele escolha
    /// bate num morro ou prédio do caminho.
    /// </summary>
    internal abstract class JeitoDeVoar : JeitoDeVeiculo
    {
        private const int PassoDeFolga = 20;

        private readonly int _folgaMinima;
        private readonly int _folgaMaxima;
        private int _folga;
        private float _relevoDaRota;
        private bool _avisouMotorParado;

        protected JeitoDeVoar(int minimaKmh, int inicialKmh, int maximaKmh,
            int folgaMinima, int folgaInicial, int folgaMaxima) : base(minimaKmh, inicialKmh, maximaKmh)
        {
            _folgaMinima = folgaMinima;
            _folgaMaxima = folgaMaxima;
            _folga = folgaInicial;
        }

        public override bool TemAltitude => true;

        public override bool EstaNoAr => Veiculo != null && Veiculo.Exists() && Veiculo.IsInAir;

        /// <summary>Altitude acima do mar, em metros.</summary>
        protected int AltitudeDeVoo => (int)Math.Ceiling(_relevoDaRota) + _folga;

        /// <summary>Quanto a tarefa do jogo deve guardar do chão, mesmo saindo da rota.</summary>
        protected int FolgaMinima => _folgaMinima;

        protected abstract bool PodeMudarAltitude { get; }

        /// <summary>O mais alto que o voo até o destino pode encontrar.</summary>
        protected abstract float MedirRelevo(Vector3 destino);

        /// <summary>Passa a altitude nova pra tarefa que já está em andamento.</summary>
        protected abstract void AplicarAltitude();

        public override void Preparar(Ped jogador, Vehicle veiculo)
        {
            base.Preparar(jogador, veiculo);
            _avisouMotorParado = false;
        }

        protected void CalcularAltitude(Vector3 destino) => _relevoDaRota = MedirRelevo(destino);

        protected string TextoDaAltitude() => Texto.De("{0} de altitude", TextoDeDistancia.Metros(AltitudeDeVoo));

        public override void MudarAltitude(int sentido)
        {
            if (!PodeMudarAltitude)
            {
                Fala.Pedir(Texto.De("Agora não dá pra mudar a altitude."));
                return;
            }

            int nova = Numeros.Limitar(_folga + sentido * PassoDeFolga, _folgaMinima, _folgaMaxima);
            if (nova == _folga)
            {
                Fala.Pedir(sentido > 0 ? Texto.De("Altitude máxima.") : Texto.De("Altitude mínima segura."));
                return;
            }

            _folga = nova;
            AplicarAltitude();
            Fala.Pedir(TextoDaAltitude() + ".");
        }

        /// <summary>Sem motor o piloto não salva o voo, e o jogador precisa saber a tempo de agir.</summary>
        protected void AvisarSeOMotorParou()
        {
            if (_avisouMotorParado || !EstaNoAr || Veiculo.IsEngineRunning)
                return;

            _avisouMotorParado = true;
            Fala.Pedir(Texto.De("Atenção: o motor parou no ar."), PrioridadeDaFala.Critica);
            Log.Info("Piloto: motor parado no ar.");
        }
    }
}

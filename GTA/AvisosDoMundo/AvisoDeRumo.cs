using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Fala o ponto cardeal (uma das 8 fatias da bússola) quando você vira pra
    /// outro lado, a pé ou no veículo. Fica calado enquanto o corpo gira sem você
    /// mandar: caindo, entrando ou saindo do veículo, ou no chão.
    /// </summary>
    internal sealed class AvisoDeRumo
    {
        private const int GrausPorFatia = 45;

        /// <summary>
        /// A fatia nova só vale passando da divisa por esta margem, pra quem anda
        /// bem em cima dela não ouvir "norte, noroeste, norte".
        /// </summary>
        private const int MargemDaDivisaEmGraus = 8;

        /// <summary>Girando no lugar, as fatias do meio do giro não são faladas: só onde você parou.</summary>
        private const int DuracaoDoRumoNovoMs = 700;

        /// <summary>Um rumo velho atrapalha quem já virou de novo.</summary>
        private const int ValidadeDoAvisoMs = 3000;

        private readonly MudancaEstavel<int> _rumo = new MudancaEstavel<int>(DuracaoDoRumoNovoMs);
        private readonly AvisoDeFundo _aviso = new AvisoDeFundo(ValidadeDoAvisoMs);
        private int _fatia = -1;

        public void Atualizar(Ped eu, int agora, bool avisar)
        {
            if (CorpoGirandoSozinho(eu))
            {
                _aviso.Largar();
                return;
            }

            int fatia = FatiaComMargem(Bussola.GrausDoHeading(Corpo.De(eu).Heading));
            if (_rumo.Mudou(fatia, agora) && avisar)
                _aviso.Trocar(Bussola.NomeDaFatia(fatia), agora);

            if (!avisar)
                _aviso.Largar();
            _aviso.Tentar(agora);
        }

        private static bool CorpoGirandoSozinho(Ped eu)
        {
            return eu.IsFalling || eu.IsInParachuteFreeFall || eu.IsGettingIntoVehicle || eu.IsJumpingOutOfVehicle
                || eu.IsRagdoll || eu.IsGettingUp || eu.IsProne;
        }

        /// <summary>A fatia em que os graus caem, mas a de antes continua enquanto eles estão perto da divisa.</summary>
        private int FatiaComMargem(int graus)
        {
            int fatia = Bussola.Fatia(graus);
            if (_fatia < 0 || fatia == _fatia || DistanciaAoCentro(graus, _fatia) > GrausPorFatia / 2f + MargemDaDivisaEmGraus)
                _fatia = fatia;
            return _fatia;
        }

        /// <summary>Quantos graus separam a direção do meio da fatia, de 0 a 180.</summary>
        private static int DistanciaAoCentro(int graus, int fatia)
        {
            int diferenca = Math.Abs(graus - fatia * GrausPorFatia) % 360;
            return diferenca > 180 ? 360 - diferenca : diferenca;
        }
    }
}

using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Pede pro jogo a rota até um marcador que não tem uma, como a letra da próxima missão.
    /// É por ela que o piloto sabe onde ficam as curvas e onde dá pra correr (RuaAFrente).
    /// Rota que o próprio jogo já desenhou não é mexida.
    /// </summary>
    internal sealed class RotaNoMapa
    {
        private Blip _marcador;

        /// <param name="marcador">O destino, ou null se não é um marcador.</param>
        public void Mostrar(Blip marcador)
        {
            Tirar();
            if (marcador == null || !marcador.Exists() || Function.Call<bool>(Hash.DOES_BLIP_HAVE_GPS_ROUTE, marcador.Handle))
                return;

            Function.Call(Hash.SET_BLIP_ROUTE, marcador.Handle, true);
            _marcador = marcador;
        }

        public void Tirar()
        {
            if (_marcador != null && _marcador.Exists())
                Function.Call(Hash.SET_BLIP_ROUTE, _marcador.Handle, false);
            _marcador = null;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Às vezes a missão põe o destino no mapa e o texto do objetivo não chega na legenda
    /// (no Prólogo, depois da explosão do cofre). Quem enxerga vê o ponto amarelo aparecer;
    /// aqui o mod diz que ele apareceu, onde fica, e liga o bipe.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDosDestinosMs = 1000;

        // Espera o texto do objetivo, que diz mais: só fala do ponto se ele não vier.
        private const int EsperaPeloTextoDoObjetivoMs = 4000;

        private readonly Intervalo _procurarDestinoNovo = new Intervalo(IntervaloDosDestinosMs);
        private readonly Persistencia _temDestinoNovo = new Persistencia();
        /// <summary>O marcador em que o bipe chegou. Quando ele some, o passo foi cumprido.</summary>
        private Blip _objetivoAlcancado;

        private readonly HashSet<int> _destinosJaDitos = new HashSet<int>();

        private void TickDestinoNovo()
        {
            if (!_procurarDestinoNovo.Passou(Relogio.Agora))
                return;

            if (!Game.IsMissionActive)
            {
                _destinosJaDitos.Clear();
                _temDestinoNovo.Zerar();
                _objetivoAlcancado = null;
                _textoDoObjetivo = null;
                _pilotoEsperaObjetivo = false;
                EsquecerOrdemDeProteger();
                return;
            }

            if (!Legendas.FalarOndeFicaOObjetivo || _rumoDoObjetivoPendente || MenuDePausaAberto
                || Game.IsLoading || Game.IsPaused || MomentoDoJogo.JogoNoControle)
            {
                _temDestinoNovo.Zerar();
                return;
            }

            if (_objetivoAlcancado != null && !_objetivoAlcancado.Exists())
            {
                _objetivoAlcancado = null;
                ProcurarProximoDoObjetivo();
                return;
            }

            // O alvo do objetivo lido ainda está lá: o passo é ele, e o ponto amarelo fica pra depois.
            bool outroPasso = _corDoObjetivo != CorDoObjetivo.Amarelo;
            if (outroPasso && _textoDoObjetivo != null && MarcadoresDaCor(_corDoObjetivo).Count > 0)
            {
                _temDestinoNovo.Zerar();
                return;
            }

            List<Blip> destinos = MarcadoresDaCor(CorDoObjetivo.Amarelo);
            _destinosJaDitos.IntersectWith(destinos.Select(destino => destino.Handle));
            Blip novo = destinos.Find(destino => !_destinosJaDitos.Contains(destino.Handle));
            if (!_temDestinoNovo.Durou(novo != null, Relogio.Agora, EsperaPeloTextoDoObjetivoMs))
                return;

            // O texto guardado de outro passo mandaria pro lugar errado, se fosse repetido agora.
            if (outroPasso)
                _textoDoObjetivo = null;

            _corDoObjetivo = CorDoObjetivo.Amarelo;
            _objetivoSoMirar = _objetivoDeAtirar = _objetivoDeSeguir = _objetivoDePegar = _objetivoTemPressa = _objetivoDeDespistar = false;
            Log.Info("Objetivo: ponto amarelo novo no mapa, sem texto do jogo.");
            DizerOndeFicaOAlvo(destinos, _textoDoObjetivo != null ? "" : Texto.De("Objetivo agora: ir até o ponto amarelo.") + " ");
        }

        /// <summary>Depois de dizer onde ficam, estes não são mais novidade.</summary>
        private void AnotarDestinosDitos(IEnumerable<Blip> alvos)
        {
            foreach (Blip alvo in alvos)
                _destinosJaDitos.Add(alvo.Handle);
            _temDestinoNovo.Zerar();
        }
    }
}

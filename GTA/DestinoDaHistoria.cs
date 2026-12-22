using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O destino que o jogo mostra sozinho: a letra da próxima missão no mapa ou a rota que a
    /// missão desenha. Quem enxerga só olha e vai. Aqui ele vira o destino do mod, com bipe e
    /// piloto, sem o jogador marcar nada. O que o jogador escolheu vem sempre antes.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaHistoriaMs = 1000;

        // Espera as falas da missão que acabou, e o objetivo lido, que diz mais.
        private const int EsperaPeloDestinoDaHistoriaMs = 4000;

        private readonly Intervalo _procurarDestinoDaHistoria = new Intervalo(IntervaloDaHistoriaMs);
        private readonly Persistencia _temDestinoDaHistoria = new Persistencia();

        /// <summary>Os que já foram marcados. O jogador que desligou o bipe não quer ele de volta.</summary>
        private readonly HashSet<string> _destinosDaHistoriaDitos = new HashSet<string>();
        private bool _historiaEmMissao;

        private void TickDestinoDaHistoria()
        {
            if (!_procurarDestinoDaHistoria.Passou(Relogio.Agora))
                return;

            if (_historiaEmMissao != Game.IsMissionActive)
            {
                _historiaEmMissao = Game.IsMissionActive;
                _destinosDaHistoriaDitos.Clear();
                _temDestinoDaHistoria.Zerar();
            }

            if (SeguindoMarcador())
                _destinosDaHistoriaDitos.Add(ChaveDoLugar(_marcadorSeguido));

            Blip novo = PodeMarcarSozinho()
                ? DestinosQueOJogoMostra().Find(destino => !_destinosDaHistoriaDitos.Contains(ChaveDoLugar(destino)))
                : null;
            if (_temDestinoDaHistoria.Durou(novo != null, Relogio.Agora, EsperaPeloDestinoDaHistoriaMs))
                MarcarDestinoDaHistoria(novo);
        }

        private bool PodeMarcarSozinho() =>
            Legendas.MarcarDestinoDoJogo && !EstaSeguindoAlvo && !Game.IsWaypointActive && !_rumoDoObjetivoPendente
            && !MenuDePausaAberto && !Game.IsLoading && !Game.IsPaused && !MomentoDoJogo.JogoNoControle
            && !(Game.IsMissionActive && (_objetivoSoMirar || _objetivoDeAtirar));

        private void MarcarDestinoDaHistoria(Blip destino)
        {
            _temDestinoDaHistoria.Zerar();
            string nome = NomeDoMarcador(destino);
            SeguirMarcador(destino, nome);
            _bipeEhDoObjetivo = Game.IsMissionActive;
            _destinosDaHistoriaDitos.Add(ChaveDoLugar(destino));
            Log.Info("Destino marcado sozinho: ícone " + (int)destino.Sprite + ".");

            string rumo = DescreverRumo(destino.Position);
            if (Game.IsMissionActive)
            {
                Fala.Pedir(Texto.De("Destino da missão: {0}, {1}. Siga o bipe.", nome, rumo));
                ContinuarProObjetivo(destino);
                return;
            }

            Fala.Pedir(Texto.De("Próxima missão: {0}, {1}. Já marquei. Ligue o piloto automático pra ir.", nome, rumo));
        }

        /// <summary>Sem nada escolhido, o piloto vai pro que o jogo mostra. Vale também depois de o bipe ser desligado.</summary>
        private bool SeguirDestinoDoJogo()
        {
            Blip destino = DestinosQueOJogoMostra().FirstOrDefault();
            if (destino == null)
                return false;

            SeguirMarcador(destino, NomeDoMarcador(destino));
            _bipeEhDoObjetivo = Game.IsMissionActive;
            return true;
        }

        /// <summary>Primeiro o que tem a rota desenhada; fora de missão, depois as missões da história, da mais perto pra mais longe.</summary>
        private static List<Blip> DestinosQueOJogoMostra()
        {
            Ped eu = Game.Player.Character;
            bool emMissao = Game.IsMissionActive;
            return World.GetAllBlips()
                .Where(b => b != null && b.Exists() && b.Sprite != BlipSprite.Waypoint
                    && !ExibicaoDoMarcador.Escondido(b) && b.Alpha != 0
                    && (TemRota(b) || (!emMissao && b.Entity == null && IconesDaHistoria.Eh(b.Sprite))))
                .OrderBy(b => TemRota(b) ? 0 : 1)
                .ThenBy(b => Geometria.Distancia2D(eu.Position, b.Position))
                .ToList();
        }

        private static bool TemRota(Blip marcador) => Function.Call<bool>(Hash.DOES_BLIP_HAVE_GPS_ROUTE, marcador.Handle);

        /// <summary>O jogo apaga e recria o mesmo marcador: o lugar e o ícone dizem que é ele.</summary>
        private static string ChaveDoLugar(Blip marcador) =>
            (int)marcador.Sprite + ":" + Math.Round(marcador.Position.X) + ":" + Math.Round(marcador.Position.Y);
    }
}

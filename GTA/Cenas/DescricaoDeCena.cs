using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Audiodescrição das cenas pelos dados do jogo: quando a cena começa, diz quem
    /// aparece, onde e a hora; quando a câmera corta pra outro lugar, diz o lugar
    /// novo e quem está lá. Não diz o que acontece: isso o jogo não conta. Numa cena
    /// com audiodescrição escrita (Audiodescricao.cs), fica quieta: o roteiro já diz quem e onde.
    /// </summary>
    public partial class ModPrincipal
    {
        // As pessoas da cena só aparecem um instante depois que ela começa.
        private const int EsperaDoComecoDaCenaMs = 500;

        private const int IntervaloDaCenaMs = 500;

        // Um corte rápido pra outro lugar e de volta não vale uma fala.
        private const int CorteFirmeMs = 1000;

        private const int ComecoDaManha = 6;
        private const int ComecoDaTarde = 12;
        private const int ComecoDaNoite = 18;

        private readonly Intervalo _olharCena = new Intervalo(IntervaloDaCenaMs);
        private readonly Persistencia _cenaComecou = new Persistencia();
        private readonly Persistencia _lugarMudou = new Persistencia();
        private bool _cenaDescrita;
        private string _lugarDescrito;

        private void TickDescricaoDeCena()
        {
            if (!Legendas.DescreverCenas || CenaTemAudiodescricao || !Function.Call<bool>(Hash.IS_CUTSCENE_PLAYING))
            {
                _cenaDescrita = false;
                _cenaComecou.Zerar();
                _lugarMudou.Zerar();
                return;
            }

            if (MenuDePausaAberto || !_olharCena.Passou(Relogio.Agora))
                return;

            if (_cenaDescrita)
                ConferirCorte();
            else if (_cenaComecou.Durou(true, Relogio.Agora, EsperaDoComecoDaCenaMs))
                DescreverComecoDaCena();
        }

        private void DescreverComecoDaCena()
        {
            RetratoDaCena retrato = RetratoDaCena.Tirar();
            _cenaDescrita = true;
            _lugarDescrito = retrato.Lugar;

            string pessoas = retrato.Pessoas();
            string inicio = pessoas == null ? Texto.De("Cena.") : Texto.De("Cena: {0}.", pessoas);

            // Crítica: a primeira legenda da cena entra na fila depois, sem cortar a descrição.
            Fala.Pedir(inicio + " " + retrato.Lugar + ". " + HoraDaCena(retrato.Fechado) + ".", PrioridadeDaFala.Critica);
        }

        private void ConferirCorte()
        {
            string lugar = RetratoDaCena.LugarDa(RetratoDaCena.Camera());
            if (!_lugarMudou.Durou(lugar != _lugarDescrito, Relogio.Agora, CorteFirmeMs))
                return;

            _lugarMudou.Zerar();
            RetratoDaCena retrato = RetratoDaCena.Tirar();
            _lugarDescrito = retrato.Lugar;

            string pessoas = retrato.Pessoas();
            Fala.Pedir(Texto.De("Corta pra {0}.", retrato.Lugar) + (pessoas == null ? "" : " " + pessoas + "."),
                PrioridadeDaFala.Critica);
        }

        /// <summary>"Noite, chuva". Num lugar fechado, o clima de fora não conta.</summary>
        private static string HoraDaCena(bool fechado)
        {
            string periodo = PeriodoDoDia(World.CurrentDate.Hour);
            return fechado ? periodo : periodo + ", " + TextoDoClima.De(World.Weather);
        }

        private static string PeriodoDoDia(int hora)
        {
            if (hora < ComecoDaManha)
                return Texto.De("Madrugada");
            if (hora < ComecoDaTarde)
                return Texto.De("Manhã");
            if (hora < ComecoDaNoite)
                return Texto.De("Tarde");
            return Texto.De("Noite");
        }
    }
}

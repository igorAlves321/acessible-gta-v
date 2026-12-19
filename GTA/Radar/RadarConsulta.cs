using System.Windows.Forms;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Consulta do radar, no NumPad Barra: um toque fala o que tem em volta,
    /// dois toques varrem a frente atrás de passagem, segurar fala onde você está.
    /// </summary>
    public partial class ModPrincipal
    {
        private readonly GestoDeTecla _gestoDaConsulta = new GestoDeTecla();
        private readonly LequeDeSondas _leque = new LequeDeSondas();

        /// <summary>A tecla de consulta desceu. O resto é decidido no tick, quando ela sobe.</summary>
        private void ApertouConsultaDoRadar() => _gestoDaConsulta.Apertar(Relogio.Agora);

        private void TickConsultaDoRadar(int agora)
        {
            bool continuaApertada = _gestoDaConsulta.Apertada && Game.IsKeyPressed(TeclaDeConsulta());

            switch (_gestoDaConsulta.Atualizar(continuaApertada, agora))
            {
                case Gesto.Toque:
                    FalarEmVolta(agora);
                    break;
                case Gesto.ToqueDuplo:
                    FalarOQueTemAFrente(agora);
                    break;
                case Gesto.Segurar:
                    FalarOndeEstou();
                    break;
            }

            if (_leque.Ativo && _leque.Terminou(agora))
                FalarLeque();
        }

        /// <summary>A tecla sozinha, sem Ctrl, Shift ou Alt, que é como o jogo informa se está apertada.</summary>
        private Keys TeclaDeConsulta()
        {
            Keys tecla = _teclas.TeclaDe(Acoes.ConsultarRadar) & Keys.KeyCode;
            return tecla == Keys.None ? Keys.Divide : tecla;
        }

        /// <summary>Um toque: a coisa mais perto em cada direção, começando pela frente.</summary>
        private void FalarEmVolta(int agora)
        {
            if (AvisouRadarDesligado() || AvisouSemLeitura(agora))
                return;

            Fala.Pedir(Texto.De("Frente: {0}. Direita: {1}. Atrás: {2}. Esquerda: {3}.",
                _zonas[ZonaFrente].Descrever(), _zonas[ZonaDireita].Descrever(),
                _zonas[ZonaAtras].Descrever(), _zonas[ZonaEsquerda].Descrever()));
        }

        /// <summary>
        /// Dois toques: a pé, lança o leque de sondas e fala quanto está livre à
        /// frente e onde tem passagem. No carro, fala só a frente.
        /// </summary>
        private void FalarOQueTemAFrente(int agora)
        {
            if (AvisouRadarDesligado())
                return;

            Ped eu = Game.Player.Character;
            if (Veiculos.AtualDe(eu) != null)
            {
                if (!AvisouSemLeitura(agora))
                    Fala.Pedir(Texto.De("Frente: {0}.", _zonas[ZonaFrente].Descrever()));
                return;
            }

            if (!_leque.Ativo)
                _leque.Lancar(eu, agora);
        }

        private void FalarLeque()
        {
            Ped eu = Game.Player.Character;
            string texto = _leque.Descrever(eu.Exists() ? Corpo.AlturaDosPes(eu) : 0f);
            if (texto != null)
            {
                Fala.Pedir(texto);
                return;
            }

            Log.Erro("O leque de \"o que tem à frente\" não recebeu resposta do jogo.");
            Fala.Pedir(Texto.De("Não deu pra olhar à frente agora. Tente de novo."), PrioridadeDaFala.Critica);
        }

        /// <summary>Segurar: rua, bairro e pra onde você está virado.</summary>
        private void FalarOndeEstou()
        {
            Entity corpo = Corpo.De(Game.Player.Character);
            Fala.Pedir(DescreverLugar(corpo.Position) + ". "
                + Texto.De("Virado para o {0}.", Bussola.PontoCardealDoHeading(corpo.Heading)));
        }

        /// <summary>Sem varredura recente, avisa em vez de dizer "livre" sem ter olhado.</summary>
        private bool AvisouSemLeitura(int agora)
        {
            if (RadarTemLeituraRecente(agora))
                return false;

            Log.Info("Consulta do radar sem varredura recente.");
            Fala.Pedir(Texto.De("O radar não conseguiu olhar agora. Tente de novo."), PrioridadeDaFala.Critica);
            return true;
        }

        private bool AvisouRadarDesligado()
        {
            if (_config.Radar.Ligado)
                return false;

            Fala.Pedir(Texto.De("Radar desligado."));
            return true;
        }
    }
}

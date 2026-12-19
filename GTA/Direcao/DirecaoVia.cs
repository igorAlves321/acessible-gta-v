using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O ciclo do que depende dos dados de rua do jogo: mantém o caminho à frente
    /// em dia e chama os avisos, o modo Completo e o encostar. Um erro aqui desliga
    /// só esta parte; o freio automático continua.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoCaminhoMs = 150;

        // Quanto de rua conhecer à frente: segundos de viagem, entre um mínimo e um máximo em metros.
        private const float SegundosDeCaminho = 6f;
        private const float CaminhoMinimo = 80f;
        private const float CaminhoMaximo = 250f;

        private readonly CaminhoAFrente _caminho = new CaminhoAFrente();
        private readonly Intervalo _atualizacaoDoCaminho = new Intervalo(IntervaloDoCaminhoMs);
        private readonly VolanteDividido _volante = new VolanteDividido();
        private readonly FreioDividido _freio = new FreioDividido();

        /// <summary>O jogo carregou os nós de rua daqui. Sem eles, não dá pra dizer nada sobre a pista.</summary>
        private bool _temDadosDeRua;
        private bool _viaFalhou;

        private void TickVia(Vehicle veiculo, float velocidade)
        {
            if (_viaFalhou)
                return;

            try
            {
                _volante.Observar(Game.GameTime);
                _freio.Observar();
                if (!PodeUsarRadarAgora())
                    return;

                if (_atualizacaoDoCaminho.Passou(Game.GameTime))
                {
                    AtualizarCaminho(veiculo, velocidade);
                    AvisarSobreAVia(veiculo, velocidade);
                }

                AvisarSePreso(veiculo, velocidade);
                if (_encostando)
                    Encostar(veiculo, velocidade);
                else
                    DirigirNoModoCompleto(veiculo, velocidade);
            }
            catch (Exception ex)
            {
                _viaFalhou = true;
                ZerarVia();
                Log.Erro("Erro no assistente de direção (dados de rua).", ex);
                Fala.Pedir("Erro no assistente de direção. O volante é seu. Só o freio automático continua.",
                    PrioridadeDaFala.Critica);
            }
        }

        private void AtualizarCaminho(Vehicle veiculo, float velocidade)
        {
            _temDadosDeRua = LeitorDePista.TemDados(veiculo.Position);
            if (!_temDadosDeRua)
            {
                _caminho.Limpar();
                return;
            }

            float alcance = Numeros.Limitar(velocidade * SegundosDeCaminho, CaminhoMinimo, CaminhoMaximo);
            _caminho.Atualizar(veiculo.Position, veiculo.ForwardVector, alcance, Game.GameTime);
        }

        /// <summary>O mod não pode mexer no carro agora: solta tudo e, se estava encostando, avisa.</summary>
        private void LargarDirecao(string motivo)
        {
            CancelarEncostar(motivo);
            SoltarFaixa(motivo);
        }

        /// <summary>Saiu do carro, trocou de modo ou ligou o piloto: esquece a rua.</summary>
        private void ZerarVia()
        {
            LargarDirecao("");
            _caminho.Limpar();
            _temDadosDeRua = false;
            ZerarAvisosDaVia();
            ZerarModoCompleto();
            _preso.Zerar();
        }

        private void DarOutraChanceAVia()
        {
            _viaFalhou = false;
            _volantePerdido = false;
        }
    }
}

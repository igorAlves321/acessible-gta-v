using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Com a opção ligada, o veículo em que o jogador está não leva dano: nem
    /// lataria amassada, nem pneu furado, nem explosão. Vale só pra ele: ao
    /// trocar de veículo ou descer, o anterior volta ao normal. Morte, prisão,
    /// troca de personagem, cena e missão também devolvem o veículo ao normal,
    /// porque um carro de missão que não explode pode travar a missão; quando
    /// passam, ele volta a ser protegido.
    /// </summary>
    internal sealed class VeiculoIndestrutivel
    {
        private readonly Interrupcao _interrupcao = new Interrupcao();
        private Vehicle _protegido;
        private bool _eraInvencivel;
        private bool _estavaLigado;
        private bool _avisouPausa;

        /// <summary>Chame com intervalo. Fala só quando uma interrupção tira a proteção de um veículo, e quando ela volta.</summary>
        public void Atualizar(bool ligado)
        {
            if (ligado && !_estavaLigado)
                _interrupcao.Comecar();
            if (!ligado)
                _avisouPausa = false;
            _estavaLigado = ligado;

            string motivo = ligado ? _interrupcao.Motivo() : null;
            if (motivo != null)
            {
                Pausar(motivo);
                return;
            }

            Vehicle atual = ligado ? Veiculos.AtualDe(Game.Player.Character) : null;
            if (MesmoVeiculo(atual, _protegido))
                return;

            Soltar();
            if (atual == null || atual.IsDead)
                return;

            Proteger(atual);
            if (_avisouPausa)
            {
                _avisouPausa = false;
                Fala.Pedir(Texto.De("Veículo indestrutível de novo."));
            }
        }

        /// <summary>Devolve o veículo protegido ao normal. Pra opção desligada, erro e fim do mod.</summary>
        public void Soltar()
        {
            Vehicle veiculo = _protegido;
            _protegido = null;
            if (veiculo == null || !veiculo.Exists())
                return;

            veiculo.IsInvincible = _eraInvencivel;
            MudarDanos(veiculo, true);
            Log.Info("Veículo indestrutível: devolvido ao normal.");
        }

        private void Pausar(string motivo)
        {
            bool tinha = _protegido != null && _protegido.Exists();
            Soltar();

            // O personagem de agora vira a base, senão uma troca deixaria a proteção em pausa pra sempre.
            _interrupcao.Comecar();

            if (tinha && !_avisouPausa)
            {
                _avisouPausa = true;
                Fala.Pedir(Texto.De("Veículo indestrutível em pausa: {0}.", motivo));
            }
        }

        private void Proteger(Vehicle veiculo)
        {
            _protegido = veiculo;
            _eraInvencivel = veiculo.IsInvincible;
            veiculo.IsInvincible = true;
            MudarDanos(veiculo, false);
            Log.Info("Veículo indestrutível: protegendo " + veiculo.Handle + ".");
        }

        /// <summary>Invencível ainda amassa, fura pneu e explode com dano grande: cada um tem a sua chave no jogo.</summary>
        private static void MudarDanos(Vehicle veiculo, bool podeEstragar)
        {
            Function.Call(Hash.SET_VEHICLE_CAN_BE_VISIBLY_DAMAGED, veiculo, podeEstragar);
            Function.Call(Hash.SET_VEHICLE_TYRES_CAN_BURST, veiculo, podeEstragar);
            Function.Call(Hash.SET_VEHICLE_WHEELS_CAN_BREAK, veiculo, podeEstragar);
            Function.Call(Hash.SET_VEHICLE_ENGINE_CAN_DEGRADE, veiculo, podeEstragar);
            Function.Call(Hash.SET_VEHICLE_EXPLODES_ON_HIGH_EXPLOSION_DAMAGE, veiculo, podeEstragar);
        }

        private static bool MesmoVeiculo(Vehicle a, Vehicle b) =>
            a == null ? b == null : b != null && a.Handle == b.Handle;
    }
}

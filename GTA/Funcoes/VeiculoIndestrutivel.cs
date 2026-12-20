using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Com a opção ligada, o veículo em que o jogador está não leva dano: nem
    /// tiro, nem fogo, nem explosão, nem pneu furado ou roda quebrada. Vale só
    /// pra ele: ao trocar de veículo ou descer, o anterior volta a ser como era
    /// antes (se uma missão já tinha deixado ele à prova de algo, continua). Morte, prisão,
    /// troca de personagem, cena e missão também devolvem o veículo ao normal,
    /// porque um carro de missão que não explode pode travar a missão; quando
    /// passam, ele volta a ser protegido.
    /// </summary>
    internal sealed class VeiculoIndestrutivel
    {
        private readonly Interrupcao _interrupcao = new Interrupcao();
        private Vehicle _protegido;
        private ProtecoesDoVeiculo _antes;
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

            _antes.Aplicar(veiculo);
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
            _antes = ProtecoesDoVeiculo.Ler(veiculo);
            ProtecoesDoVeiculo.Todas.Aplicar(veiculo);
            Log.Info("Veículo indestrutível: protegendo " + veiculo.Handle + ".");
        }

        private static bool MesmoVeiculo(Vehicle a, Vehicle b) =>
            a == null ? b == null : b != null && a.Handle == b.Handle;
    }

    /// <summary>
    /// As chaves de dano do veículo que o jogo deixa ler, pra devolver cada uma
    /// como estava. As que o jogo não deixa ler (amassar, desgaste do motor) o
    /// mod não toca: não teria como desfazer sem chutar o valor de antes.
    /// </summary>
    internal struct ProtecoesDoVeiculo
    {
        public bool Invencivel;
        public bool ContraTiro;
        public bool ContraFogo;
        public bool ContraExplosao;
        public bool PneuFura;
        public bool RodaQuebra;

        public static ProtecoesDoVeiculo Todas => new ProtecoesDoVeiculo
        {
            Invencivel = true,
            ContraTiro = true,
            ContraFogo = true,
            ContraExplosao = true,
            PneuFura = false,
            RodaQuebra = false,
        };

        public static ProtecoesDoVeiculo Ler(Vehicle veiculo) => new ProtecoesDoVeiculo
        {
            Invencivel = veiculo.IsInvincible,
            ContraTiro = veiculo.IsBulletProof,
            ContraFogo = veiculo.IsFireProof,
            ContraExplosao = veiculo.IsExplosionProof,
            PneuFura = veiculo.CanTiresBurst,
            RodaQuebra = veiculo.CanWheelsBreak,
        };

        public void Aplicar(Vehicle veiculo)
        {
            veiculo.IsInvincible = Invencivel;
            veiculo.IsBulletProof = ContraTiro;
            veiculo.IsFireProof = ContraFogo;
            veiculo.IsExplosionProof = ContraExplosao;
            veiculo.CanTiresBurst = PneuFura;
            veiculo.CanWheelsBreak = RodaQuebra;
        }
    }
}

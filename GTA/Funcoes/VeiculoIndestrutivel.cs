using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Com a opção ligada, o veículo em que o jogador está não leva dano: nem
    /// tiro, nem fogo, nem explosão, nem batida, nem golpe, nem pneu furado ou
    /// roda quebrada. Vale só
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
            Log.Info("Veículo indestrutível: protegendo " + veiculo.Handle + ". Antes: " + _antes + ".");
        }

        private static bool MesmoVeiculo(Vehicle a, Vehicle b) =>
            a == null ? b == null : b != null && a.Handle == b.Handle;
    }

    /// <summary>
    /// As chaves de dano do veículo, pra devolver cada uma como estava. As
    /// proteções (tiro, fogo, explosão, batida, golpe) e o pneu são lidos do
    /// jogo; a roda não tem leitura confiável e volta ao padrão. Amassar e o
    /// desgaste do motor o mod não toca: o jogo não deixa ler, e não teria como
    /// desfazer sem chutar o valor de antes.
    /// </summary>
    internal struct ProtecoesDoVeiculo
    {
        /// <summary>O jogo cria todo veículo com a roda quebrável.</summary>
        private const bool RodaQuebraDeFabrica = true;

        public bool Invencivel;
        public bool ContraTiro;
        public bool ContraFogo;
        public bool ContraExplosao;
        public bool ContraBatida;
        public bool ContraGolpe;
        public bool PneuFura;
        public bool RodaQuebra;

        /// <summary>O que o SHVDN leu da roda, só pro log: a leitura não volta pro jogo.</summary>
        public bool RodaQuebraLida;

        public static ProtecoesDoVeiculo Todas => new ProtecoesDoVeiculo
        {
            Invencivel = true,
            ContraTiro = true,
            ContraFogo = true,
            ContraExplosao = true,
            ContraBatida = true,
            ContraGolpe = true,
            PneuFura = false,
            RodaQuebra = false,
        };

        public static ProtecoesDoVeiculo Ler(Vehicle veiculo) => new ProtecoesDoVeiculo
        {
            Invencivel = veiculo.IsInvincible,
            ContraTiro = veiculo.IsBulletProof,
            ContraFogo = veiculo.IsFireProof,
            ContraExplosao = veiculo.IsExplosionProof,
            ContraBatida = veiculo.IsCollisionProof,
            ContraGolpe = veiculo.IsMeleeProof,

            // O pneu vem do native GET_VEHICLE_TYRES_CAN_BURST: é o que o jogo diz.
            PneuFura = veiculo.CanTiresBurst,

            // A roda o SHVDN lê direto da memória e, se não acha onde ela fica nesta
            // versão do jogo, devolve false sem avisar. Um false lido não separa "missão
            // travou a roda" de "leitura falhou", e devolver false por engano deixaria o
            // veículo com roda inquebrável pra sempre. Por isso volta sempre o de fábrica.
            RodaQuebra = RodaQuebraDeFabrica,
            RodaQuebraLida = veiculo.CanWheelsBreak,
        };

        public void Aplicar(Vehicle veiculo)
        {
            veiculo.IsInvincible = Invencivel;
            veiculo.IsBulletProof = ContraTiro;
            veiculo.IsFireProof = ContraFogo;
            veiculo.IsExplosionProof = ContraExplosao;
            veiculo.IsCollisionProof = ContraBatida;
            veiculo.IsMeleeProof = ContraGolpe;
            veiculo.CanTiresBurst = PneuFura;
            veiculo.CanWheelsBreak = RodaQuebra;
        }

        /// <summary>"invencível sim, tiro não, ...", pro log.</summary>
        public override string ToString()
        {
            return "invencível " + SimOuNao(Invencivel) + ", tiro " + SimOuNao(ContraTiro)
                + ", fogo " + SimOuNao(ContraFogo) + ", explosão " + SimOuNao(ContraExplosao)
                + ", batida " + SimOuNao(ContraBatida) + ", golpe " + SimOuNao(ContraGolpe)
                + ", pneu fura " + SimOuNao(PneuFura) + ", roda quebra lida " + SimOuNao(RodaQuebraLida);
        }

        private static string SimOuNao(bool valor) => valor ? "sim" : "não";
    }
}

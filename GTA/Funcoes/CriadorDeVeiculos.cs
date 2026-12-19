using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Cria um veículo perto do jogador, em etapas: carrega o modelo, procura uma
    /// vaga (um lugar por tick), cria, e devolve o modelo pro jogo.
    /// </summary>
    public sealed class CriadorDeVeiculos
    {
        private enum Etapa { Parado, Carregando, ProcurandoVaga }

        private const int LimiteDoCarregamentoMs = 10000;
        private const int IntervaloDaVigiaMs = 1000;

        // Mais alto que isso, em metros, o jogador está voando ou caindo.
        private const float AlturaMaximaDoChao = 5f;

        private readonly VeiculosCriados _criados = new VeiculosCriados();
        private readonly Intervalo _vigia = new Intervalo(IntervaloDaVigiaMs);
        private Etapa _etapa = Etapa.Parado;
        private ModeloDeVeiculo _pedido;
        private VagaPraVeiculo _vaga;
        private int _pedidoEm;

        /// <summary>Começa a criar, ou fala por que não dá.</summary>
        public void Criar(ModeloDeVeiculo pedido)
        {
            string motivo = _etapa != Etapa.Parado
                ? "Espere, ainda estou criando " + _pedido.Nome + "."
                : MotivoPraNaoCriar();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _pedido = pedido;
            _pedidoEm = Game.GameTime;
            _etapa = Etapa.Carregando;
            pedido.Modelo.Request();
            Fala.Pedir("Criando " + pedido.Nome + ".");
        }

        private static string MotivoPraNaoCriar()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
                return motivo;

            Ped eu = Game.Player.Character;
            if (Corpo.EmInterior(eu))
                return "Vá pra rua pra criar um veículo.";

            // Na água a altura é até o fundo, então só vale em terra.
            Entity corpo = Corpo.De(eu);
            bool noAr = !corpo.IsInWater && corpo.HeightAboveGround > AlturaMaximaDoChao;
            return noAr ? "Você está no ar. Desça pra criar um veículo." : null;
        }

        public void Tick()
        {
            if (Game.IsPaused)
                return;

            if (_vigia.Passou(Game.GameTime))
                AvisarSumidos();

            if (_etapa == Etapa.Carregando)
                EsperarModelo();
            else if (_etapa == Etapa.ProcurandoVaga)
                ProcurarVaga();
        }

        /// <summary>Larga o pedido atual e devolve o modelo pro jogo.</summary>
        public void Cancelar()
        {
            if (_etapa == Etapa.Parado)
                return;

            _etapa = Etapa.Parado;
            _vaga = null;
            _pedido.Modelo.MarkAsNoLongerNeeded();
        }

        /// <summary>Cancela e deixa os veículos criados por conta do jogo. Pra erro e pro fim do mod.</summary>
        public void Encerrar()
        {
            Cancelar();
            _criados.Liberar();
        }

        private void EsperarModelo()
        {
            if (_pedido.Modelo.IsLoaded)
            {
                _vaga = new VagaPraVeiculo(Game.Player.Character, _pedido.Modelo);
                _etapa = Etapa.ProcurandoVaga;
            }
            else if (Game.GameTime - _pedidoEm > LimiteDoCarregamentoMs)
            {
                Falhar("O jogo não carregou " + _pedido.Nome + ".");
            }
        }

        private void ProcurarVaga()
        {
            if (_vaga.Continuar(out Vector3 posicao))
                Colocar(posicao);
            else if (_vaga.Acabou)
                Falhar(BuscaDePouso.AndaNaAgua(_pedido.Modelo)
                    ? _pedido.Nome + " precisa de água livre por perto."
                    : "Sem espaço livre pra " + _pedido.Nome + " aqui. Vá pra um lugar mais aberto.");
        }

        private void Colocar(Vector3 posicao)
        {
            string apagado = _criados.AbrirEspaco();
            Ped eu = Game.Player.Character;
            Vehicle veiculo = World.CreateVehicle(_pedido.Modelo, posicao, Corpo.De(eu).Heading);
            if (veiculo == null || !veiculo.Exists())
            {
                Falhar("O jogo não deixou criar " + _pedido.Nome + ".");
                return;
            }

            _criados.Guardar(veiculo, _pedido.Nome);
            if (!BuscaDePouso.AndaNaAgua(_pedido.Modelo))
                veiculo.PlaceOnGround();

            string texto = _pedido.Nome + " criado " + OndeFicou(eu, veiculo) + ".";
            if (apagado != null)
                texto += " Apaguei o mais antigo que você criou, " + apagado + ".";
            Cancelar();
            Fala.Pedir(texto);
        }

        private static string OndeFicou(Ped eu, Vehicle veiculo)
        {
            Geometria.LadoDoAlvo(Corpo.De(eu), veiculo.Position, out float frente, out float direita);
            return Bussola.LadoRelativo(frente, direita) + ", a "
                + TextoDeDistancia.Metros(Geometria.Distancia2D(eu.Position, veiculo.Position));
        }

        private void Falhar(string motivo)
        {
            Cancelar();
            Fala.Pedir(motivo, PrioridadeDaFala.Critica);
        }

        private void AvisarSumidos()
        {
            foreach (string nome in _criados.Sumidos())
                Fala.Pedir("O jogo apagou " + nome + ".", PrioridadeDaFala.Critica);
        }
    }
}

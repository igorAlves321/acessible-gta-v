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

        private const int IntervaloDaVigiaMs = 1000;

        private readonly VeiculosCriados _criados = new VeiculosCriados();
        private readonly Intervalo _vigia = new Intervalo(IntervaloDaVigiaMs);
        private Etapa _etapa = Etapa.Parado;
        private ModeloDeVeiculo _pedido;
        private CargaDeModelo _carga;
        private VagaPraVeiculo _vaga;

        /// <summary>Começa a criar, ou fala por que não dá.</summary>
        public void Criar(ModeloDeVeiculo pedido)
        {
            string motivo = _etapa != Etapa.Parado
                ? Texto.De("Espere, ainda estou criando {0}.", _pedido.Nome)
                : MotivoPraNaoCriar();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _pedido = pedido;
            _etapa = Etapa.Carregando;
            _carga = new CargaDeModelo(pedido.Modelo);
            Fala.Pedir(Texto.De("Criando {0}.", pedido.Nome));
        }

        private static string MotivoPraNaoCriar()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
                return motivo;

            Ped eu = Game.Player.Character;
            if (Corpo.EmInterior(eu))
                return Texto.De("Vá pra rua pra criar um veículo.");

            return Corpo.NoAr(eu) ? Texto.De("Você está no ar. Desça pra criar um veículo.") : null;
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
            _carga.Soltar();
        }

        /// <summary>Cancela e deixa os veículos criados por conta do jogo. Pra erro e pro fim do mod.</summary>
        public void Encerrar()
        {
            Cancelar();
            _criados.Liberar();
        }

        private void EsperarModelo()
        {
            switch (_carga.Estado)
            {
                case EstadoDaCarga.Pronto:
                    _vaga = new VagaPraVeiculo(Game.Player.Character, _pedido.Modelo);
                    _etapa = Etapa.ProcurandoVaga;
                    break;
                case EstadoDaCarga.Falhou:
                    Falhar(Texto.De("O jogo não carregou {0}.", _pedido.Nome));
                    break;
            }
        }

        private void ProcurarVaga()
        {
            if (_vaga.Continuar(out Vector3 posicao))
                Colocar(posicao);
            else if (_vaga.Acabou)
                Falhar(BuscaDePouso.AndaNaAgua(_pedido.Modelo)
                    ? Texto.De("{0} precisa de água livre por perto.", _pedido.Nome)
                    : Texto.De("Sem espaço livre pra {0} aqui. Vá pra um lugar mais aberto.", _pedido.Nome));
        }

        private void Colocar(Vector3 posicao)
        {
            Ped eu = Game.Player.Character;
            Vehicle veiculo = World.CreateVehicle(_pedido.Modelo, posicao, Corpo.De(eu).Heading);
            if (veiculo == null || !veiculo.Exists())
            {
                Falhar(Texto.De("O jogo não deixou criar {0}.", _pedido.Nome));
                return;
            }

            string apagado = _criados.AbrirEspaco();
            _criados.Guardar(veiculo, _pedido.Nome);
            if (!BuscaDePouso.AndaNaAgua(_pedido.Modelo))
                veiculo.PlaceOnGround();

            string texto = Configuracao.Atual.Veiculo.EntrarNoVeiculoCriado
                ? Entrar(eu, veiculo)
                : DescreverCriado(eu, veiculo);
            if (apagado != null)
                texto += " " + Texto.De("Apaguei o mais antigo que você criou, {0}.", apagado);
            Cancelar();
            Fala.Pedir(texto);
        }

        /// <summary>
        /// No banco do motorista, o lado e a distância não servem mais: diz só que
        /// você está nele. Se o jogo não pôs você lá, diz onde o veículo ficou, como sem a opção.
        /// </summary>
        private string Entrar(Ped eu, Vehicle veiculo)
        {
            veiculo.NeedsToBeHotwired = false;
            eu.SetIntoVehicle(veiculo, VehicleSeat.Driver);
            if (eu.IsInVehicle(veiculo))
                return Texto.De("{0} criado. Você está no banco do motorista.", _pedido.Nome);

            Log.Info("Criar veículo: o jogo não pôs o jogador no banco do motorista.");
            return DescreverCriado(eu, veiculo);
        }

        private string DescreverCriado(Ped eu, Vehicle veiculo)
        {
            Geometria.LadoDoAlvo(Corpo.De(eu), veiculo.Position, out float frente, out float direita);
            return Texto.De("{0} criado {1}, a {2}.", _pedido.Nome, Bussola.LadoRelativo(frente, direita),
                TextoDeDistancia.Metros(Geometria.Distancia2D(eu.Position, veiculo.Position)));
        }

        private void Falhar(string motivo)
        {
            Cancelar();
            Fala.Pedir(motivo, PrioridadeDaFala.Critica);
        }

        private void AvisarSumidos()
        {
            foreach (string nome in _criados.Sumidos())
                Fala.Pedir(Texto.De("O jogo apagou {0}.", nome), PrioridadeDaFala.Critica);
        }
    }
}

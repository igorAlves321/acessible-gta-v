using System;
using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu de dois níveis: a lista de categorias e, ao escolher uma, os modelos
    /// dela, com "Voltar às categorias" no fim (um passo pra trás do primeiro).
    /// Depois das categorias vêm as opções: entrar no veículo criado e o mordomo
    /// trazer o modelo escolhido, em vez de ele aparecer perto de você.
    /// </summary>
    public sealed class MenuDeCriarVeiculo
    {
        // Trem fica de fora: criado como veículo comum, ele derruba o jogo.
        private static readonly KeyValuePair<VehicleClass, string>[] Categorias =
        {
            Categoria(VehicleClass.Compacts, "Compactos"),
            Categoria(VehicleClass.Sedans, "Sedãs"),
            Categoria(VehicleClass.SUVs, "Utilitários esportivos"),
            Categoria(VehicleClass.Coupes, "Cupês"),
            Categoria(VehicleClass.Muscle, "Carros potentes"),
            Categoria(VehicleClass.SportsClassics, "Esportivos clássicos"),
            Categoria(VehicleClass.Sports, "Esportivos"),
            Categoria(VehicleClass.Super, "Superesportivos"),
            Categoria(VehicleClass.OpenWheel, "Carros de corrida"),
            Categoria(VehicleClass.OffRoad, "Fora de estrada"),
            Categoria(VehicleClass.Motorcycles, "Motos"),
            Categoria(VehicleClass.Cycles, "Bicicletas"),
            Categoria(VehicleClass.Vans, "Vans"),
            Categoria(VehicleClass.Commercial, "Caminhões"),
            Categoria(VehicleClass.Industrial, "Industriais"),
            Categoria(VehicleClass.Utility, "Utilitários e reboques"),
            Categoria(VehicleClass.Service, "Serviço, como táxi e ônibus"),
            Categoria(VehicleClass.Emergency, "Emergência"),
            Categoria(VehicleClass.Military, "Militares"),
            Categoria(VehicleClass.Boats, "Barcos"),
            Categoria(VehicleClass.Helicopters, "Helicópteros"),
            Categoria(VehicleClass.Planes, "Aviões"),
        };

        private readonly CriadorDeVeiculos _criador;
        private readonly Action<ModeloDeVeiculo> _pedirAoMordomo;
        private readonly ListaDeModelos _modelos = new ListaDeModelos();
        private readonly MenuDeGrupos _grupos;
        private int _categoriaAberta;

        /// <param name="pedirAoMordomo">Manda o mordomo trazer o modelo. Ele mesmo fala se não der.</param>
        public MenuDeCriarVeiculo(CriadorDeVeiculos criador, Action<ModeloDeVeiculo> pedirAoMordomo)
        {
            _criador = criador;
            _pedirAoMordomo = pedirAoMordomo;
            var itensDasCategorias = new List<ItemDeMenu>();
            for (int i = 0; i < Categorias.Length; i++)
            {
                int indice = i;
                itensDasCategorias.Add(ItemDeMenu.Comando(Categorias[i].Value, () => Abrir(indice)));
            }

            // Depois das categorias, pra o índice de cada uma continuar sendo o da lista.
            itensDasCategorias.Add(ItemDeMenu.Opcao("Entrar no veículo criado",
                () => Opcoes.EntrarNoVeiculoCriado, ligado => Gravar(o => o.EntrarNoVeiculoCriado = ligado)));
            itensDasCategorias.Add(ItemDeMenu.Opcao("Mordomo traz o veículo",
                () => Opcoes.MordomoTrazOVeiculoCriado, ligado => Gravar(o => o.MordomoTrazOVeiculoCriado = ligado),
                LembreteDoMordomo));

            _grupos = new MenuDeGrupos("Criar veículo", itensDasCategorias, "Voltar às categorias", "Categorias.");
        }

        public MenuFalado Menu => _grupos.Menu;

        private static ConfiguracaoDosVeiculos Opcoes => Configuracao.Atual.Veiculo;

        private static void Gravar(Action<ConfiguracaoDosVeiculos> mudar)
        {
            mudar(Opcoes);
            Configuracao.Atual.Salvar();
        }

        private static string LembreteDoMordomo() => Opcoes.MordomoTrazOVeiculoCriado
            ? Texto.De("Precisa do mordomo, no menu Seguranças. Ele só traz carro, moto ou caminhão.")
            : "";

        /// <summary>Cria aqui ou pede ao mordomo, conforme a opção.</summary>
        private void Pedir(ModeloDeVeiculo modelo)
        {
            if (Opcoes.MordomoTrazOVeiculoCriado)
                _pedirAoMordomo(modelo);
            else
                _criador.Criar(modelo);
        }

        /// <summary>Continua a montar a lista da categoria escolhida, se houver uma.</summary>
        public void Tick()
        {
            if (!_modelos.Montando)
                return;

            List<ModeloDeVeiculo> prontos = _modelos.Continuar();
            if (prontos != null)
                MostrarModelos(prontos);
        }

        public void Cancelar() => _modelos.Cancelar();

        private void Abrir(int categoria)
        {
            _categoriaAberta = categoria;
            _modelos.Comecar(Categorias[categoria].Key);
        }

        private void MostrarModelos(List<ModeloDeVeiculo> modelos)
        {
            string nome = Texto.De(Categorias[_categoriaAberta].Value);
            if (modelos.Count == 0)
            {
                Fala.Pedir(Texto.De("{0}: nenhum modelo neste jogo.", nome));
                return;
            }

            List<ItemDeMenu> itens = modelos.ConvertAll(
                modelo => ItemDeMenu.Comando(() => modelo.Nome, () => Pedir(modelo)));
            string quantos = modelos.Count == 1 ? Texto.De("1 modelo") : Texto.De("{0} modelos", modelos.Count);
            _grupos.Mostrar(_categoriaAberta, itens, nome + ", " + quantos);
        }

        private static KeyValuePair<VehicleClass, string> Categoria(VehicleClass classe, string nome)
        {
            return new KeyValuePair<VehicleClass, string>(classe, nome);
        }
    }
}

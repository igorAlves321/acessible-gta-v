using System.Collections.Generic;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// Menu de dois níveis: a lista de categorias e, ao escolher uma, os modelos
    /// dela, com "Voltar às categorias" no fim (um passo pra trás do primeiro).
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
        private readonly ListaDeModelos _modelos = new ListaDeModelos();
        private readonly ItemDeMenu[] _itensDasCategorias;
        private int _categoriaAberta;

        public MenuDeCriarVeiculo(CriadorDeVeiculos criador)
        {
            _criador = criador;
            _itensDasCategorias = new ItemDeMenu[Categorias.Length];
            for (int i = 0; i < Categorias.Length; i++)
            {
                int indice = i;
                _itensDasCategorias[i] = ItemDeMenu.Comando(Categorias[i].Value, () => Abrir(indice));
            }

            Menu = new MenuFalado("Criar veículo", _itensDasCategorias);
        }

        public MenuFalado Menu { get; }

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
                modelo => ItemDeMenu.Comando(() => modelo.Nome, () => _criador.Criar(modelo)));
            itens.Add(ItemDeMenu.Comando("Voltar às categorias", VoltarAsCategorias));

            Menu.TrocarItens(itens);
            string quantos = modelos.Count == 1 ? Texto.De("1 modelo") : Texto.De("{0} modelos", modelos.Count);
            Fala.Pedir(nome + ", " + quantos + ". " + Menu.DescreverItemAtual());
        }

        private void VoltarAsCategorias()
        {
            Menu.TrocarItens(_itensDasCategorias, _categoriaAberta);
            Fala.Pedir(Texto.De("Categorias.") + " " + Menu.DescreverItemAtual());
        }

        private static KeyValuePair<VehicleClass, string> Categoria(VehicleClass classe, string nome)
        {
            return new KeyValuePair<VehicleClass, string>(classe, nome);
        }
    }
}

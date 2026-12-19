using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Cria um segurança perto do jogador, em etapas: carrega o modelo, acha um lugar livre e cria.</summary>
    internal sealed class CriadorDeSegurancas
    {
        private const PedHash ModeloDoMordomo = PedHash.Highsec01SMM;
        private const PedHash ModeloDosOutros = PedHash.Highsec02SMM;

        private const int Municao = 9999;
        private const int Pontaria = 60; // de 0 a 100

        // Números de SET_PED_COMBAT_ATTRIBUTES.
        private const int PodeUsarCobertura = 0;
        private const int PodeAtirarDoVeiculo = 2;
        private const int PodeSairDoVeiculo = 3;
        private const int SempreLuta = 5;
        private const int LutaDesarmadoContraArmado = 46;

        private readonly EquipeDeSegurancas _equipe;
        private CargaDeModelo _carga;
        private VagaPraVeiculo _vaga;
        private int _numero;

        public CriadorDeSegurancas(EquipeDeSegurancas equipe)
        {
            _equipe = equipe;
        }

        public bool Ocupado => _carga != null;

        public void Criar(int numero)
        {
            _numero = numero;
            _vaga = null;
            _carga = new CargaDeModelo(numero == Seguranca.NumeroDoMordomo ? ModeloDoMordomo : ModeloDosOutros);
        }

        public void Cancelar()
        {
            _carga?.Soltar();
            _carga = null;
            _vaga = null;
        }

        public void Tick()
        {
            if (_carga == null)
                return;

            if (_vaga != null)
                ProcurarLugar();
            else if (_carga.Estado == EstadoDaCarga.Pronto)
                _vaga = new VagaPraVeiculo(Game.Player.Character, _carga.Modelo);
            else if (_carga.Estado == EstadoDaCarga.Falhou)
                Falhar(Texto.De("O jogo não carregou o segurança."));
        }

        private void ProcurarLugar()
        {
            if (_vaga.Continuar(out Vector3 lugar))
                Colocar(lugar);
            else if (_vaga.Acabou)
                Falhar(Texto.De("Sem espaço livre pro segurança aqui. Vá pra um lugar mais aberto."));
        }

        private void Colocar(Vector3 lugar)
        {
            // O jogo cria a pessoa a partir da altura do chão.
            if (Terreno.TentarChao(lugar, out float chao))
                lugar.Z = chao;

            Ped eu = Game.Player.Character;
            Ped pessoa = World.CreatePed(_carga.Modelo, lugar, eu.Heading);
            if (pessoa == null || !pessoa.Exists())
            {
                Falhar(Texto.De("O jogo não deixou criar o segurança."));
                return;
            }

            Seguranca novo = _equipe.Entrar(pessoa, _numero);
            Cancelar();
            Preparar(pessoa);
            novo.Curar();
            novo.Defender(Configuracao.Atual.Segurancas.Defender);
            novo.Seguir();
            Fala.Pedir(Texto.De("{0} com você, {1}.", novo.Nome, TextoDePosicao.NoChaoAte(pessoa.Position)));
        }

        private static void Preparar(Ped pessoa)
        {
            pessoa.Weapons.Give(WeaponHash.MicroSMG, Municao, false, true);
            pessoa.Weapons.Give(WeaponHash.CarbineRifle, Municao, true, true);
            pessoa.Accuracy = Pontaria;
            pessoa.Money = 0;
            pessoa.CanSufferCriticalHits = false;
            pessoa.DropsEquippedWeaponOnDeath = false;
            pessoa.CanBeDraggedOutOfVehicle = false;

            Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, pessoa, 0, false);
            MudarJeitoDeLutar(pessoa, PodeUsarCobertura, true);
            MudarJeitoDeLutar(pessoa, PodeAtirarDoVeiculo, true);
            MudarJeitoDeLutar(pessoa, PodeSairDoVeiculo, false);
            MudarJeitoDeLutar(pessoa, SempreLuta, true);
            MudarJeitoDeLutar(pessoa, LutaDesarmadoContraArmado, true);

            // A mira automática do jogo não gruda nele.
            Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, pessoa, Game.Player, false);
        }

        private static void MudarJeitoDeLutar(Ped pessoa, int atributo, bool ligado)
        {
            Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, pessoa, atributo, ligado);
        }

        private void Falhar(string motivo)
        {
            Cancelar();
            Fala.Pedir(motivo, PrioridadeDaFala.Critica);
        }
    }
}

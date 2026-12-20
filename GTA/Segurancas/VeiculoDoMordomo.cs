using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O último veículo que o mordomo trouxe. Se foi criado pelo mod, é apagado no
    /// fim; se já era do jogo, só volta a ser como era.
    /// </summary>
    internal sealed class VeiculoDoMordomo
    {
        private const int BuzinadaMs = 1500;

        private Vehicle _veiculo;
        private bool _criado;
        private bool _eraPersistente;

        public Vehicle Atual => _veiculo != null && _veiculo.Exists() ? _veiculo : null;

        /// <summary>Soltar apagaria o veículo: o mod criou e o jogador não está nele.</summary>
        public bool VaiSumir => Atual != null && _criado && !Game.Player.Character.IsInVehicle(Atual);

        /// <summary>Passa a cuidar do veículo e solta o anterior.</summary>
        public void Guardar(Vehicle veiculo, bool criado)
        {
            if (_veiculo == null || _veiculo != veiculo)
            {
                Soltar();
                _veiculo = veiculo;
                _criado = criado;
                _eraPersistente = !criado && veiculo.IsPersistent;
            }

            // O jogo não pode sumir com ele no meio do caminho. Se já é de algum
            // script do jogo (carro pessoal, por exemplo), já não some, e marcar de
            // novo tiraria ele desse script (SET_ENTITY_AS_MISSION_ENTITY pega o
            // veículo de outro script), que perderia o controle dele pra sempre.
            if (!veiculo.IsPersistent)
                veiculo.IsPersistent = true;

            // O jogador não precisa fazer ligação direta quando pegar.
            veiculo.PreviouslyOwnedByPlayer = true;
            veiculo.NeedsToBeHotwired = false;
        }

        /// <summary>Apaga se o mod criou. Com o jogador dentro, o jogo é que some com ele depois.</summary>
        public void Soltar()
        {
            Vehicle veiculo = Atual;
            _veiculo = null;
            if (veiculo == null)
                return;

            if (_criado)
                Descarte.VeiculoCriado(veiculo);
            else if (!_eraPersistente)
                veiculo.MarkAsNoLongerNeeded();
        }

        public string Descrever()
        {
            return Atual == null
                ? Texto.De("nenhum")
                : Veiculos.Nome(Atual) + ", " + TextoDePosicao.NoChaoAte(Atual.Position);
        }

        /// <summary>A buzina sai do lugar do veículo, então serve de guia pro ouvido.</summary>
        public void Buzinar()
        {
            if (Atual == null)
            {
                Fala.Pedir(Texto.De("O mordomo não trouxe nenhum veículo."));
                return;
            }

            Atual.SoundHorn(BuzinadaMs);
            Fala.Pedir(Descrever() + ".");
        }
    }
}

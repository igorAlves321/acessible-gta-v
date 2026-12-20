using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Traz os seguranças pra perto do jogador, um por vez: num banco livre do
    /// veículo dele ou num lugar livre em volta.
    /// </summary>
    internal sealed class ReuniaoDaEquipe
    {
        private enum NoVeiculo
        {
            SemLugar,
            Entrou,

            /// <summary>O jogo não deixou ele entrar no grupo: ele já avisou e ficou onde estava.</summary>
            ForaDoGrupo,
        }

        private readonly Queue<Seguranca> _faltam = new Queue<Seguranca>();
        private VagaPraVeiculo _vaga;
        private int _trazidos;

        public bool EmAndamento => _faltam.Count > 0;

        public void Comecar(IEnumerable<Seguranca> quem)
        {
            Cancelar();
            foreach (Seguranca seguranca in quem)
                _faltam.Enqueue(seguranca);
        }

        public void Cancelar()
        {
            _faltam.Clear();
            _vaga = null;
            _trazidos = 0;
        }

        public void Tick()
        {
            if (!EmAndamento)
                return;

            Seguranca vez = _faltam.Peek();
            if (!vez.Vivo || vez.Ordem == OrdemDoSeguranca.EmServico)
            {
                Proximo();
                return;
            }

            Ped eu = Game.Player.Character;
            if (_vaga == null)
                Embarcar(eu, vez);
            else if (_vaga.Continuar(out Vector3 lugar))
                Colocar(vez, lugar);
            else if (_vaga.Acabou)
            {
                Fala.Pedir(Texto.De("Sem espaço pra trazer {0} aqui.", vez.Nome));
                Proximo();
            }
        }

        /// <summary>Num banco livre do veículo do jogador; sem banco, procura um lugar em volta.</summary>
        private void Embarcar(Ped eu, Seguranca quem)
        {
            switch (EntrarNoVeiculoDe(eu, quem))
            {
                case NoVeiculo.SemLugar:
                    _vaga = new VagaPraVeiculo(eu, quem.Pessoa.Model);
                    break;
                case NoVeiculo.Entrou:
                    Chegou();
                    break;
                default:
                    Proximo();
                    break;
            }
        }

        private static NoVeiculo EntrarNoVeiculoDe(Ped eu, Seguranca quem)
        {
            Vehicle veiculo = Veiculos.AtualDe(eu);
            if (veiculo == null)
                return NoVeiculo.SemLugar;
            if (quem.Pessoa.IsInVehicle(veiculo))
                return NoVeiculo.Entrou;

            VehicleSeat banco = Veiculos.BancoDePassageiroLivre(veiculo);
            if (banco == VehicleSeat.None)
                return NoVeiculo.SemLugar;

            // Fora do grupo, ele ficaria no carro sem seguir: ao descer, você o deixaria lá dentro.
            if (!quem.Seguir())
                return NoVeiculo.ForaDoGrupo;

            quem.Pessoa.SetIntoVehicle(veiculo, banco);
            return NoVeiculo.Entrou;
        }

        private void Colocar(Seguranca quem, Vector3 lugar)
        {
            // Fora do grupo, ele fica onde estava e não conta entre os trazidos.
            if (!quem.Seguir())
            {
                Proximo();
                return;
            }

            // Também tira a pessoa do veículo em que ela estiver.
            quem.Pessoa.Task.ClearAllImmediately();
            quem.Pessoa.Position = lugar;
            Chegou();
        }

        private void Chegou()
        {
            _trazidos++;
            Proximo();
        }

        private void Proximo()
        {
            _vaga = null;
            _faltam.Dequeue();
            if (EmAndamento)
                return;

            if (_trazidos > 0)
                Fala.Pedir(_trazidos == 1
                    ? Texto.De("1 segurança perto de você.")
                    : Texto.De("{0} seguranças perto de você.", _trazidos));
            Cancelar();
        }
    }
}

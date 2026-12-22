using GTA;

namespace GtaAcessivel
{
    /// <summary>Quem o piloto a pé acompanha, e descer do carro quando a missão manda seguir alguém que está a pé.</summary>
    public partial class ModPrincipal
    {
        /// <summary>Mais longe que isso, é melhor chegar perto de carro antes.</summary>
        private const float PertoPraDescerM = 40f;

        /// <summary>O objetivo manda seguir alguém. Buscar alguém de carro também marca a pessoa, e aí não é pra descer.</summary>
        private bool _objetivoDeSeguir;

        /// <summary>A pessoa do marcador seguido, a pé e sem ser inimiga, ou null.</summary>
        private Ped PessoaPraAcompanhar()
        {
            if (!SeguindoMarcador() || !(_marcadorSeguido.Entity is Ped pessoa) || !pessoa.Exists()
                || pessoa.IsDead || pessoa.IsInVehicle())
                return null;

            bool inimiga = CorDoMarcador(_marcadorSeguido) == CorDoObjetivo.Vermelho || InimigosVivos().Contains(pessoa);
            return inimiga ? null : pessoa;
        }

        /// <summary>Dirigindo, com ordem de seguir quem está a pé e perto: desce e o piloto a pé continua. True se desceu.</summary>
        private bool DescerPraAcompanhar(Vehicle veiculo)
        {
            if (veiculo == null || !_objetivoDeSeguir || !Game.IsMissionActive || !_config.Direcao.PilotoTerminaAPe)
                return false;

            Ped pessoa = PessoaPraAcompanhar();
            if (pessoa == null || Geometria.Distancia2D(veiculo.Position, pessoa.Position) > PertoPraDescerM)
                return false;

            string aviso = Texto.De("{0} está a pé. Vou descer e acompanhar.", NomeDePessoa.De(pessoa));
            if (_pilotoLigado)
                DesligarPiloto(new FimDoPiloto(aviso), false);
            else
                Fala.Pedir(aviso, PrioridadeDaFala.Critica);
            DescerDoCarro();
            return true;
        }
    }
}

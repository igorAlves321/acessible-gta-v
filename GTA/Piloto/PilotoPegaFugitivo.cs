using System;
using System.Collections.Generic;
using System.Linq;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O alvo da missão foge num veículo, como o motoqueiro de "Pegue a moto". A pé ninguém
    /// alcança: o piloto pega o carro que chega nele mais rápido e persegue. Quando o alvo
    /// larga o veículo, o piloto para, desce e entra nele, se era pra pegar.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoFugitivoMs = 500;

        /// <summary>Uma arrancada curta (o Lamar manobrando) ainda não é fuga.</summary>
        private const int CertezaDaFugaMs = 1000;
        private const int EntrePerseguicoesMs = 5000;
        private const float FugindoMs = 3f; // m/s

        /// <summary>Num tiroteio, só persegue de carro o último, e longe: perto, dá pra atirar.</summary>
        private const float LongePraAtirarM = 60f;

        private const float CarroPraPerseguirM = 120f;
        private const float CorridaAPeMs = 6f; // m/s

        // O que cada defeito do carro custa, em segundos, comparado com correr até um mais longe.
        private const float ArrombarS = 5f;
        private const float SemLugarProCompanheiroS = 8f;
        private const float CarroLentoS = 10f;
        private const int CarroLentoKmh = 130;

        /// <summary>As missões falham com o alvo a uns 500 m. Daqui em diante não dá mais pra esperar ninguém entrar.</summary>
        private const float LongePraEsperarM = 300f;

        private readonly Intervalo _checagemDoFugitivo = new Intervalo(IntervaloDoFugitivoMs);
        private readonly Persistencia _fugindoComOPilotoParado = new Persistencia();
        private readonly Persistencia _fugindoDoPilotoAPe = new Persistencia();
        private int _podePerseguirEm;
        private bool _avisouSemCarro;

        /// <summary>O último objetivo manda pegar algo, como "Pegue a moto".</summary>
        private bool _objetivoDePegar;

        /// <summary>O alvo do objetivo está indo embora num veículo. Lido a cada meio segundo.</summary>
        private bool _alvoFugindo;

        private void TickFugitivo()
        {
            if (!_checagemDoFugitivo.Passou(Game.GameTime))
                return;

            Blip alvo = MarcadorDoObjetivo();
            _alvoFugindo = Foge(alvo);
            if (!_alvoFugindo)
                _avisouSemCarro = false;

            // O objetivo é o mesmo, e nenhuma fala nova vai ligar o piloto: quem liga é a fuga.
            bool parado = !_pilotoLigado && !_descendoDoCarro && !_rumoDoObjetivoPendente && VaiContinuarProObjetivo()
                && !MenuDePausaAberto && !MomentoDoJogo.JogoNoControle;
            if (!_fugindoComOPilotoParado.Durou(_alvoFugindo && parado, Game.GameTime, CertezaDaFugaMs)
                || Game.GameTime < _podePerseguirEm)
                return;

            _podePerseguirEm = Game.GameTime + EntrePerseguicoesMs;
            if (!SeguindoMarcador())
            {
                SeguirMarcador(alvo, NomeDoMarcador(alvo));
                _bipeEhDoObjetivo = true;
            }

            LigarPiloto();
        }

        /// <summary>O marcador seguido ou, sem ele, o do último objetivo lido. Null fora de missão.</summary>
        private Blip MarcadorDoObjetivo()
        {
            if (!Game.IsMissionActive)
                return null;
            if (SeguindoMarcador())
                return _marcadorSeguido;
            return _corDoObjetivo == CorDoObjetivo.Nenhuma ? null : MarcadoresDaCor(_corDoObjetivo).FirstOrDefault();
        }

        private bool Foge(Blip alvo)
        {
            Vehicle veiculo = CarroDoMarcador(alvo);
            if (!Game.IsMissionActive || veiculo == null || !Veiculos.EhDeRua(veiculo) || veiculo.Speed < FugindoMs
                || veiculo == Veiculos.AtualDe(Game.Player.Character))
                return false;

            // O amigo que chega de carro pra buscar o jogador também anda, e é pra entrar com ele.
            if (_objetivoDePegar)
                return !EhAmigoDaMissao(veiculo.Driver);
            return _objetivoDeSeguir || _objetivoTemPressa || (_objetivoDeAtirar && EhOUltimoDaLuta(veiculo));
        }

        private bool EhOUltimoDaLuta(Vehicle veiculo) =>
            veiculo.Position.DistanceTo(Game.Player.Character.Position) >= LongePraAtirarM
            && MarcadoresDaCor(CorDoObjetivo.Vermelho).Count == 1
            && InimigosVivos().TrueForAll(inimigo => inimigo.IsInVehicle(veiculo));

        /// <summary>O piloto ia a pé e o alvo arrancou: troca pra um carro. True se trocou.</summary>
        private bool TrocouPraPerseguirDeCarro()
        {
            // Indo pro carro da perseguição, já está trocado. Indo tomar o veículo do alvo, ele arrancou antes.
            bool jaTrocou = _jeitoDoPiloto is PilotoAteOVeiculo ate && ate.Veiculo != CarroDoMarcadorSeguido();
            bool aPe = _jeitoDoPiloto is PilotoAPe && !jaTrocou && !IndoPraProtecao && !IndoPraPosicaoDeTiro;
            if (!_fugindoDoPilotoAPe.Durou(aPe && _alvoFugindo, Game.GameTime, CertezaDaFugaMs))
                return false;

            Ped eu = _jeitoDoPiloto.Jogador;
            if (PegarVeiculo(eu))
                return true;
            if (!(_jeitoDoPiloto is PilotoAteOVeiculo))
                return false;

            // Ele ia montar no veículo que acabou de arrancar: sem carro, segue atrás a pé.
            LigarPilotoCom(Array.Find(_jeitosDeIr, jeito => jeito.Serve(null)), eu, null);
            return true;
        }

        /// <summary>O objetivo manda pegar um veículo e tem alguém parado nele, que não é amigo: o jogador tira a pessoa ao entrar.</summary>
        private Vehicle VeiculoPraTomar()
        {
            Vehicle veiculo = CarroDoMarcadorSeguido();
            bool tomar = Game.IsMissionActive && _objetivoDePegar && veiculo != null && veiculo.Speed < FugindoMs
                && veiculo.IsDriveable && !EhAmigoDaMissao(veiculo.Driver);
            return tomar ? veiculo : null;
        }

        /// <summary>O carro que põe o jogador atrás do alvo mais cedo, ou null.</summary>
        private Vehicle CarroPraPerseguir(Ped eu, Vehicle alvo)
        {
            bool temCompanheiro = CompanheiroPerto(eu) != null;
            Vehicle melhor = World.GetNearbyVehicles(eu, CarroPraPerseguirM)
                .Where(veiculo => veiculo != alvo && ServePraPerseguir(veiculo))
                .OrderBy(veiculo => SegundosPraSair(eu, veiculo, temCompanheiro))
                .FirstOrDefault();
            if (melhor != null || _avisouSemCarro)
                return melhor;

            _avisouSemCarro = true;
            Log.Info("Perseguição: nenhum carro vazio por perto.");
            Fala.Pedir(Texto.De("Ele está fugindo e não achei carro vazio por perto. Vou a pé."), PrioridadeDaFala.Critica);
            return null;
        }

        private static bool ServePraPerseguir(Vehicle veiculo)
        {
            if (DaPraEntrar(veiculo) == null || veiculo.IsUpsideDown
                || !(veiculo.Model.IsCar || veiculo.Model.IsMotorcycle) || Corpo.EhInterior(veiculo.Position))
                return false;

            switch (veiculo.LockStatus)
            {
                case VehicleLockStatus.CannotEnter:
                case VehicleLockStatus.PlayerCannotEnter:
                case VehicleLockStatus.IgnoredByPlayer:
                    return false;
                default:
                    return true;
            }
        }

        private static float SegundosPraSair(Ped eu, Vehicle veiculo, bool temCompanheiro)
        {
            float segundos = eu.Position.DistanceTo(veiculo.Position) / CorridaAPeMs;
            if (veiculo != Game.Player.LastVehicle)
                segundos += ArrombarS;
            if (temCompanheiro && Veiculos.BancoDePassageiroLivre(veiculo) == VehicleSeat.None)
                segundos += SemLugarProCompanheiroS;
            if (RitmoDoPiloto.LimiteDoCarroKmh(veiculo) < CarroLentoKmh)
                segundos += CarroLentoS;
            return segundos;
        }

        /// <summary>Quem o jogador perseguiria já está longe: esperar o companheiro entrar perderia o alvo.</summary>
        private bool PerseguicaoNaoEspera() =>
            _alvoFugindo && LerDestino() is GTA.Math.Vector3 alvo
            && Geometria.Distancia2D(Game.Player.Character.Position, alvo) > LongePraEsperarM;

        /// <summary>Numa moto, uma batida derruba quem dirige. Um carro bateria de volta, e a missão pode querer ele inteiro.</summary>
        private bool DeveDerrubar(Vehicle alvo)
        {
            if (!Game.IsMissionActive || !Veiculos.TemOutroMotorista(alvo) || !Veiculos.EhDeDuasRodas(alvo)
                || EhAmigoDaMissao(alvo.Driver))
                return false;
            return _objetivoDePegar || (_objetivoDeAtirar && _corDoObjetivo == CorDoObjetivo.Vermelho);
        }

        /// <summary>O objetivo é pegar este veículo, e o piloto pode entrar nele.</summary>
        private bool EhPraPegar(Vehicle veiculo)
        {
            if (!Game.IsMissionActive || !_objetivoDePegar || !_config.Direcao.PilotoEntraNoVeiculo || DaPraEntrar(veiculo) == null)
                return false;

            List<Blip> marcados = MarcadoresDaCor(_corDoObjetivo);
            return marcados.Exists(marcador => marcador.Entity is Vehicle marcado && marcado == veiculo);
        }

        /// <summary>
        /// O piloto dirigindo terminou, e o veículo do objetivo está ali sem ninguém no volante:
        /// perto, desce pra pegar; longe, leva o carro até ele. True se o piloto continua.
        /// </summary>
        private bool VaiPegarOVeiculoDoObjetivo(FimDoPiloto fim)
        {
            var perseguicao = _jeitoDoPiloto as PilotoDePerseguicao;
            if (perseguicao == null && !(_jeitoDoPiloto is PilotoDeCarro))
                return false;

            Ped eu = _jeitoDoPiloto.Jogador;
            Vehicle veiculo = perseguicao?.Alvo ?? MarcadorDoObjetivo()?.Entity as Vehicle;
            if (veiculo == null || veiculo == Veiculos.AtualDe(eu) || !EhPraPegar(veiculo))
                return false;

            bool perto = Geometria.Distancia2D(eu.Position, veiculo.Position) <= PertoPraDescerM;
            if (!perto && (perseguicao == null || fim.CarroPreso))
                return false;

            DesligarPiloto(new FimDoPiloto(Texto.De("{0} está sem ninguém, {1}. Vou pegar.",
                Veiculos.Nome(veiculo), TextoDePosicao.DoJogadorAte(veiculo.Position))), false);
            SeguirObjetivoSePreciso();
            if (perto)
                DescerDoCarro();
            else
                LigarPiloto();
            return true;
        }
    }
}

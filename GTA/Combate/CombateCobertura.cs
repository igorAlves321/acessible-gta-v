using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>Numa luta a pé, aponta onde se proteger do inimigo mais perto: bipe do lado da cobertura e fala.</summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaCoberturaMs = 2500;

        /// <summary>Mais velha que isso, a leitura não serve mais pro menu: o jogador já se mexeu.</summary>
        private const int ValidadeDaCoberturaMs = 5000;

        /// <summary>A essa distância o bipe da cobertura fica no volume mais baixo.</summary>
        private const float CoberturaLonge = 12f; // metros

        private readonly Intervalo _procuraDeCobertura = new Intervalo(IntervaloDaCoberturaMs);
        private readonly BuscaDeCobertura _buscaDeCobertura = new BuscaDeCobertura();
        private readonly VigiaDeCobertura _vigiaDeCobertura = new VigiaDeCobertura();
        private bool _achouCobertura;
        private Vector3 _cobertura;
        private int _coberturaLidaEm;

        /// <summary>A última varredura viu inimigo vivo.</summary>
        private bool EmLuta => InimigosEmDia && InimigosVivos().Count > 0;

        private void TickCobertura()
        {
            // Recolhe todo frame, mesmo que a busca não valha mais: senão o jogo perde as sondas.
            if (_buscaDeCobertura.Ativa && _buscaDeCobertura.Terminou(Relogio.Agora))
                ReceberCobertura();

            if (!EmLuta)
            {
                _vigiaDeCobertura.Esquecer();
                _coberturaLidaEm = 0;
                return;
            }

            if (PodeProcurarCobertura() && !_buscaDeCobertura.Ativa && _procuraDeCobertura.Passou(Game.GameTime))
                _buscaDeCobertura.Lancar(Game.Player.Character, InimigosVivos()[0].Position, Relogio.Agora);
        }

        /// <summary>A pé, em terra e fora de uma cobertura. Já protegido, o bipe só atrapalharia.</summary>
        private bool PodeProcurarCobertura()
        {
            Ped eu = Game.Player.Character;
            return _config.Combate.AvisarCobertura
                && EmLuta
                && !eu.IsInVehicle()
                && !eu.IsInCover
                && !eu.IsGoingIntoCover
                && !eu.IsSwimming
                && !Corpo.NoAr(eu);
        }

        private void ReceberCobertura()
        {
            Ped eu = Game.Player.Character;
            _coberturaLidaEm = Game.GameTime;
            _achouCobertura = _buscaDeCobertura.TentarAchar(eu.Position, out _cobertura);

            // Enquanto as sondas voltavam, o jogador pode ter entrado num carro ou numa cobertura.
            if (!_achouCobertura || !PodeProcurarCobertura())
                return;

            TocarBipeDaCobertura(eu, _cobertura);
            if (_vigiaDeCobertura.DeveFalar(_cobertura, Game.GameTime))
                Fala.Pedir(Texto.De("Cobertura, {0}.", TextoDePosicao.NoChaoAte(_cobertura)));
        }

        private void TocarBipeDaCobertura(Ped eu, Vector3 lugar)
        {
            Geometria.LadoDoAlvo(eu, lugar, out float frente, out float direita);
            float proximidade = 1f - Geometria.Distancia2D(eu.Position, lugar) / CoberturaLonge;
            SonsDoCombate.Cobertura(direita, frente < 0f, proximidade, Numeros.Limitar01(_config.Combate.Volume));
        }

        /// <summary>Pro menu do combate: onde está a cobertura da última busca, a partir de onde o jogador está agora.</summary>
        private string CoberturaMaisProxima()
        {
            if (!_config.Combate.AvisarCobertura)
                return Texto.De("desligado");
            if (!EmLuta)
                return Texto.De("só durante um combate");
            if (Game.Player.Character.IsInCover)
                return Texto.De("você já está numa cobertura");
            if (_coberturaLidaEm == 0 || Game.GameTime - _coberturaLidaEm > ValidadeDaCoberturaMs)
                return SemLeituraDeInimigos;

            return _achouCobertura ? TextoDePosicao.NoChaoAte(_cobertura) : Texto.De("nenhuma");
        }
    }
}

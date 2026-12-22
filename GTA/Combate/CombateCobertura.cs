using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Numa luta a pé, aponta onde se proteger do inimigo mais perto: bipe do
    /// lado da cobertura e fala. A busca tem duas etapas, cada uma esperando as
    /// sondas dela: a roda acha os candidatos e a confirmação vê se escondem.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaCoberturaMs = 2500;

        /// <summary>Com o piloto andando ferido: em 2,5 s ele passaria pela proteção sem ver.</summary>
        private const int IntervaloDaCoberturaUrgenteMs = 500;

        /// <summary>Mais velha que isso, a leitura não serve mais pro menu: o jogador já se mexeu.</summary>
        private const int ValidadeDaCoberturaMs = 5000;

        /// <summary>A essa distância o bipe da cobertura fica no volume mais baixo.</summary>
        private const float CoberturaLonge = 12f; // metros

        private readonly Intervalo _procuraDeCobertura = new Intervalo(IntervaloDaCoberturaMs);
        private readonly Intervalo _procuraUrgente = new Intervalo(IntervaloDaCoberturaUrgenteMs);
        private readonly BuscaDeCobertura _buscaDeCobertura = new BuscaDeCobertura();
        private readonly ConfirmacaoDeCobertura _confirmacaoDeCobertura = new ConfirmacaoDeCobertura();
        private readonly VigiaDeCobertura _vigiaDeCobertura = new VigiaDeCobertura();
        private Vector3 _inimigoDaCobertura;
        private bool _achouCobertura;
        private Vector3 _cobertura;
        private int _coberturaLidaEm;

        /// <summary>Relogio.Agora de quando a cobertura achada ficou esperando a vez de bipar. Zero = nada esperando.</summary>
        private int _bipeDaCoberturaDesde;

        /// <summary>A última varredura viu inimigo vivo.</summary>
        private bool EmLuta(List<Ped> inimigos) => InimigosEmDia && inimigos.Count > 0;

        private void TickCobertura()
        {
            List<Ped> inimigos = InimigosVivos();
            int agora = Relogio.Agora;

            // Recolhe todo frame, mesmo que a busca não valha mais: senão o jogo perde as sondas.
            if (_buscaDeCobertura.Ativa && _buscaDeCobertura.Terminou(agora))
                ConfirmarCandidatos(agora);
            if (_confirmacaoDeCobertura.Ativa && _confirmacaoDeCobertura.Terminou(agora))
                ReceberCobertura(inimigos, agora);

            if (!EmLuta(inimigos))
            {
                _vigiaDeCobertura.Esquecer();
                _coberturaLidaEm = 0;
                _bipeDaCoberturaDesde = 0;
                return;
            }

            if (!PodeProcurarCobertura(inimigos))
            {
                _bipeDaCoberturaDesde = 0;
                return;
            }

            if (_bipeDaCoberturaDesde != 0)
                BiparCoberturaNaVez(agora);

            bool buscando = _buscaDeCobertura.Ativa || _confirmacaoDeCobertura.Ativa;
            if (!buscando && (_procuraDeCobertura.Passou(Game.GameTime)
                || (PilotoFerido() && _procuraUrgente.Passou(Game.GameTime))))
            {
                _inimigoDaCobertura = inimigos[0].Position;
                _buscaDeCobertura.Lancar(Game.Player.Character, _inimigoDaCobertura, agora);
            }
        }

        /// <summary>A pé, em terra e fora de uma cobertura. Já protegido, o bipe só atrapalharia.</summary>
        private bool PodeProcurarCobertura(List<Ped> inimigos)
        {
            Ped eu = Game.Player.Character;
            return (_config.Combate.AvisarCobertura || PilotoUsaProtecao)
                && EmLuta(inimigos)
                && !eu.IsInVehicle()
                && !eu.IsInCover
                && !eu.IsGoingIntoCover
                && !eu.IsSwimming
                && !Corpo.NoAr(eu);
        }

        private void ConfirmarCandidatos(int agora)
        {
            List<Vector3> candidatos = _buscaDeCobertura.Candidatos(ConfirmacaoDeCobertura.MaximoDeLugares);
            if (candidatos.Count == 0)
            {
                GuardarCobertura(false, Vector3.Zero);
                return;
            }

            _confirmacaoDeCobertura.Lancar(candidatos, _inimigoDaCobertura, _buscaDeCobertura.AlturaDosPes,
                Game.Player.Character, agora);
        }

        private void ReceberCobertura(List<Ped> inimigos, int agora)
        {
            bool achou = _confirmacaoDeCobertura.TentarAchar(out Vector3 lugar);
            GuardarCobertura(achou, lugar);

            // Enquanto as sondas voltavam, o jogador pode ter entrado num carro ou numa cobertura.
            if (!achou || !_config.Combate.AvisarCobertura || !PodeProcurarCobertura(inimigos))
                return;

            _bipeDaCoberturaDesde = agora;
            if (_vigiaDeCobertura.DeveFalar(lugar, Game.GameTime))
                Fala.Pedir(Texto.De("Cobertura, {0}.", TextoDePosicao.NoChaoAte(lugar)));
        }

        private void GuardarCobertura(bool achou, Vector3 lugar)
        {
            _achouCobertura = achou;
            _cobertura = lugar;
            _coberturaLidaEm = Game.GameTime;
        }

        /// <summary>Espera o bipe do radar ou dos inimigos acabar, como eles esperam um pelo outro, mas não pra sempre.</summary>
        private void BiparCoberturaNaVez(int agora)
        {
            bool alguemAcabouDeBipar = agora - _ultimoBipe < FolgaDepoisDoRadarMs;
            if (alguemAcabouDeBipar && agora - _bipeDaCoberturaDesde < EsperaMaximaPeloRadarMs)
                return;

            _bipeDaCoberturaDesde = 0;
            TocarBipeDaCobertura(Game.Player.Character, _cobertura);
            _ultimoBipe = agora + (int)(SonsDoCombate.DuracaoDaCobertura * 1000f);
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
            Ped eu = Game.Player.Character;
            if (!_config.Combate.AvisarCobertura)
                return Texto.De("desligado");
            if (eu.IsInVehicle())
                return Texto.De("só a pé");
            if (!EmLuta(InimigosVivos()))
                return Texto.De("só durante um combate");
            if (eu.IsInCover)
                return Texto.De("você já está numa cobertura");
            if (_coberturaLidaEm == 0 || Game.GameTime - _coberturaLidaEm > ValidadeDaCoberturaMs)
                return SemLeituraDeInimigos;

            return _achouCobertura ? TextoDePosicao.NoChaoAte(_cobertura) : Texto.De("nenhuma");
        }
    }
}

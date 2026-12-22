using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Numa luta a pé, diz onde se proteger do inimigo mais perto: o lado, a
    /// distância e, chegando nela, o botão de encostar. A busca tem duas etapas, cada uma esperando as
    /// sondas dela: a roda acha os candidatos e a confirmação vê se escondem.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaCoberturaMs = 2500;

        /// <summary>Com o piloto andando ferido: em 2,5 s ele passaria pela proteção sem ver.</summary>
        private const int IntervaloDaCoberturaUrgenteMs = 500;

        /// <summary>Mais velha que isso, a leitura não serve mais pro menu: o jogador já se mexeu.</summary>
        private const int ValidadeDaCoberturaMs = 5000;

        private readonly Intervalo _procuraDeCobertura = new Intervalo(IntervaloDaCoberturaMs);
        private readonly Intervalo _procuraUrgente = new Intervalo(IntervaloDaCoberturaUrgenteMs);
        private readonly BuscaDeCobertura _buscaDeCobertura = new BuscaDeCobertura();
        private readonly ConfirmacaoDeCobertura _confirmacaoDeCobertura = new ConfirmacaoDeCobertura();
        private readonly VigiaDeCobertura _vigiaDeCobertura = new VigiaDeCobertura();
        private Vector3 _inimigoDaCobertura;
        private bool _achouCobertura;
        private Vector3 _cobertura;
        private int _coberturaLidaEm;

        /// <summary>O aviso está ligado e o piloto não está cuidando da proteção.</summary>
        private bool _falaCobertura;

        /// <summary>A última varredura viu inimigo vivo.</summary>
        private bool EmLuta(List<Ped> inimigos) => InimigosEmDia && inimigos.Count > 0;

        private void TickCobertura()
        {
            List<Ped> inimigos = InimigosVivos();
            int agora = Relogio.Agora;
            _falaCobertura = AvisoToca(AvisoCalavel.Cobertura, _config.Combate.AvisarCobertura);

            // Recolhe todo frame, mesmo que a busca não valha mais: senão o jogo perde as sondas.
            if (_buscaDeCobertura.Ativa && _buscaDeCobertura.Terminou(agora))
                ConfirmarCandidatos(agora);
            if (_confirmacaoDeCobertura.Ativa && _confirmacaoDeCobertura.Terminou(agora))
                ReceberCobertura(inimigos, agora);

            if (!EmLuta(inimigos))
            {
                _vigiaDeCobertura.Esquecer();
                _coberturaLidaEm = 0;
                return;
            }

            if (!PodeProcurarCobertura(inimigos))
                return;

            AvisarChegadaNaCobertura();

            bool buscando = _buscaDeCobertura.Ativa || _confirmacaoDeCobertura.Ativa;
            if (!buscando && (_procuraDeCobertura.Passou(Game.GameTime)
                || (PilotoFerido() && _procuraUrgente.Passou(Game.GameTime))))
            {
                _inimigoDaCobertura = inimigos[0].Position;
                _buscaDeCobertura.Lancar(Game.Player.Character, _inimigoDaCobertura, agora);
            }
        }

        /// <summary>A pé, em terra e fora de uma cobertura. Já protegido, o aviso só atrapalharia.</summary>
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
            if (!achou || !_falaCobertura || !PodeProcurarCobertura(inimigos))
                return;

            Ped eu = Game.Player.Character;
            float distancia = Geometria.Distancia2D(eu.Position, lugar);
            if (!_vigiaDeCobertura.DeveFalar(lugar, distancia, Game.GameTime))
                return;

            Geometria.LadoDoAlvo(eu, lugar, out float frente, out float direita);
            Fala.Pedir(Texto.De("Proteção {0}, {1}.", Bussola.LadoRelativo(frente, direita), TextoDeDistancia.Metros(distancia)));
        }

        /// <summary>Do lado da proteção ainda falta encostar: o som diz que chegou, e a fala, o botão.</summary>
        private void AvisarChegadaNaCobertura()
        {
            bool vale = _falaCobertura && _achouCobertura && Game.GameTime - _coberturaLidaEm <= ValidadeDaCoberturaMs;
            if (!vale || !_vigiaDeCobertura.AcabouDeChegar(Geometria.Distancia2D(Game.Player.Character.Position, _cobertura)))
                return;

            BipeDoAlvo.TocarChegada();
            Fala.Pedir(TeclaDoJogo.TentarDoJogador(Control.Cover, out string tecla)
                ? Texto.De("Proteção. Aperte {0}.", tecla)
                : Texto.De("Proteção aqui."), PrioridadeDaFala.Importante);
        }

        private void GuardarCobertura(bool achou, Vector3 lugar)
        {
            _achouCobertura = achou;
            _cobertura = lugar;
            _coberturaLidaEm = Game.GameTime;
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

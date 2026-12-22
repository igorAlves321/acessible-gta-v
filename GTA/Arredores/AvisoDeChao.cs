using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Avisa queda, barranco e água antes de o jogador a pé chegar lá.</summary>
    public partial class ModPrincipal
    {
        // Quanto mais rápido, mais longe olha.
        private const float SegundosOlhadosAFrente = 1.2f;
        private const float AlcanceMinimoDoChao = 3f;
        private const float AlcanceMaximoDoChao = 8f;

        /// <summary>Abaixo disso, em m/s, o jogador está parado, e vale o lado pra onde ele olha.</summary>
        private const float VelocidadeDeQuemAnda = 0.5f;

        /// <summary>Com menos que isso, uma escada comum já dispararia.</summary>
        private const float MenorQuedaPermitida = 1.2f;

        private const int IntervaloEntreCaminhadasMs = 100;
        private const int IntervaloEntreTonsDeChaoMs = 1500;
        private const int SemRespostaAteAvisarMs = 10000;

        private readonly CaminhadaNoChao _caminhada = new CaminhadaNoChao();
        private readonly PerigoLembrado _quedaLembrada = new PerigoLembrado();
        private readonly PerigoLembrado _aguaLembrada = new PerigoLembrado();
        private readonly Intervalo _entreCaminhadas = new Intervalo(IntervaloEntreCaminhadasMs);
        private readonly Intervalo _entreTonsDeChao = new Intervalo(IntervaloEntreTonsDeChaoMs);
        private int _semRespostaDesde;
        private bool _avisouChaoSemResposta;
        private bool _avisaQueda;
        private bool _avisaAgua;

        private void TickAvisoDeChao()
        {
            Ped eu = Game.Player.Character;
            _avisaQueda = AvisoToca(AvisoCalavel.Queda, _config.Arredores.AvisarQueda);
            _avisaAgua = AvisoToca(AvisoCalavel.Agua, _config.Arredores.AvisarAgua);
            if ((!_avisaQueda && !_avisaAgua) || !EstaAndandoNoChao(eu))
            {
                PararAvisoDeChao();
                return;
            }

            _caminhada.Continuar();
            if (_caminhada.Estado == EstadoDaCaminhada.Andando)
                return;

            TratarFimDaCaminhada(eu);
            _caminhada.Parar();

            if (_entreCaminhadas.Passou(Game.GameTime))
                ComecarCaminhada(eu);
        }

        private void PararAvisoDeChao()
        {
            _caminhada.Parar();
            _semRespostaDesde = 0;
        }

        private void TratarFimDaCaminhada(Ped eu)
        {
            _quedaLembrada.EsquecerSeLonge(eu.Position);
            _aguaLembrada.EsquecerSeLonge(eu.Position);

            switch (_caminhada.Estado)
            {
                case EstadoDaCaminhada.AchouPerigo:
                    _semRespostaDesde = 0;
                    AvisarPerigoNoChao(_caminhada.Perigo, eu);
                    break;
                case EstadoDaCaminhada.SemPerigo:
                    _semRespostaDesde = 0;
                    break;
                case EstadoDaCaminhada.SemResposta:
                    ConferirFaltaDeResposta();
                    break;
            }
        }

        private void ComecarCaminhada(Ped eu)
        {
            Vector3 velocidade = Geometria.SemAltura(eu.Velocity);
            float rapidez = velocidade.Length();

            _caminhada.Comecar(eu,
                Geometria.DirecaoNoChao(rapidez > VelocidadeDeQuemAnda ? velocidade : eu.ForwardVector),
                Numeros.Limitar(rapidez * SegundosOlhadosAFrente, AlcanceMinimoDoChao, AlcanceMaximoDoChao),
                Math.Max(MenorQuedaPermitida, _config.Arredores.QuedaMinima));
        }

        /// <summary>Fala só o perigo novo. O já falado repete só o tom, e só com o jogador indo pra ele.</summary>
        private void AvisarPerigoNoChao(PerigoNoChao perigo, Ped eu)
        {
            bool ehAgua = perigo.Tipo == TipoDePerigo.Agua;
            if (!(ehAgua ? _avisaAgua : _avisaQueda))
                return;

            bool novo = (ehAgua ? _aguaLembrada : _quedaLembrada).EhNovo(perigo);
            bool repetirTom = eu.Velocity.Length() > VelocidadeDeQuemAnda && _entreTonsDeChao.Passou(Game.GameTime);
            if (!novo && !repetirTom)
                return;

            if (novo)
                Fala.Pedir(perigo.Descrever(), PrioridadeDaFala.Critica);

            _entreTonsDeChao.Reiniciar(Game.GameTime);
            if (ehAgua)
                TocarTomDeAgua();
            else
                TocarTomDeQueda();
        }

        /// <summary>Sem resposta não é "sem chão". Se durar, o jogador precisa saber que está sem o aviso.</summary>
        private void ConferirFaltaDeResposta()
        {
            int agora = Game.GameTime;
            if (_semRespostaDesde == 0)
                _semRespostaDesde = agora;
            if (_avisouChaoSemResposta || agora - _semRespostaDesde < SemRespostaAteAvisarMs)
                return;

            _avisouChaoSemResposta = true;
            Log.Erro("As sondas de chão estão sem resposta do jogo.");
            Fala.Pedir(Texto.De("O aviso de queda e água está sem resposta do jogo."), PrioridadeDaFala.Critica);
        }

        private static bool EstaAndandoNoChao(Ped eu)
        {
            return !eu.IsSwimming
                && !eu.IsFalling
                && !eu.IsJumping
                && !eu.IsClimbing
                && !eu.IsVaulting
                && !eu.IsRagdoll
                && !eu.IsInParachuteFreeFall
                && !NaEscadaDeMao(eu)
                // Sem a colisão do mapa carregada, todo chão pareceria um buraco.
                && Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, eu);
        }
    }
}

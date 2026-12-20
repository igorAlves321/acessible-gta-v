using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// O jogo guia o paraquedas do jogador até o alvo, como faz com os
    /// paraquedistas das missões: abre na altura escolhida e plana até lá.
    /// Não fala nada: devolve o que dizer.
    /// </summary>
    internal sealed class PousoGuiadoDeParaquedas
    {
        /// <summary>O alvo que anda (um barco, um caminhão) é seguido; parado, o ponto fica.</summary>
        private const float AlvoAndou = 3f;

        private Ped _quem;
        private AlvoDePrecisao _alvo;
        private Vector3 _ultimoPonto;
        private int _alturaPraAbrir;
        private bool _abriu;

        public bool Ativo => _quem != null;

        public void Comecar(Ped quem, AlvoDePrecisao alvo, int alturaPraAbrir)
        {
            _quem = quem;
            _alvo = alvo;
            _alturaPraAbrir = alturaPraAbrir;
            _abriu = AlturaDeVoo.ParaquedasAberto(quem);
            _ultimoPonto = PontoDoPouso();
            Function.Call(Hash.TASK_PARACHUTE_TO_TARGET, quem, _ultimoPonto.X, _ultimoPonto.Y, _ultimoPonto.Z);
            Log.Info("Pouso guiado de paraquedas até " + _ultimoPonto + ".");
        }

        /// <summary>Chame a cada meio segundo. Devolve o que falar, ou null.</summary>
        public string Conferir()
        {
            if (!_quem.Exists() || _quem.IsDead)
            {
                Largar();
                return null;
            }

            if (!AlturaDeVoo.DeParaquedas(_quem) && !_quem.IsInAir)
                return Pousou();

            string aviso = AbrirSeChegouNaAltura();
            SeguirOAlvo();
            return aviso;
        }

        /// <summary>Devolve o paraquedas ao jogador.</summary>
        public void Cancelar()
        {
            if (_quem != null && _quem.Exists())
                _quem.Task.ClearAll();
            Largar();
        }

        private string AbrirSeChegouNaAltura()
        {
            if (_abriu || !_quem.IsInParachuteFreeFall || _quem.HeightAboveGround > _alturaPraAbrir)
                return null;

            _abriu = true;
            Function.Call(Hash.FORCE_PED_TO_OPEN_PARACHUTE, _quem);
            return Texto.De("Abrindo o paraquedas.");
        }

        private void SeguirOAlvo()
        {
            if (!_alvo.Existe)
                return;

            Vector3 ponto = PontoDoPouso();
            if (Geometria.Distancia2D(ponto, _ultimoPonto) <= AlvoAndou)
                return;

            _ultimoPonto = ponto;
            Function.Call(Hash.SET_PARACHUTE_TASK_TARGET, _quem, ponto.X, ponto.Y, ponto.Z);
        }

        private string Pousou()
        {
            float longe = Geometria.Distancia2D(_quem.Position, _alvo.Posicao);
            Largar();
            return Texto.De("Pousou a {0} de {1}.", TextoDeDistancia.Metros(longe), _alvo.Nome);
        }

        /// <summary>Em cima do alvo: num prédio, o teto; numa coisa, o teto dela.</summary>
        private Vector3 PontoDoPouso()
        {
            Vector3 ponto = _alvo.Posicao;
            return new Vector3(ponto.X, ponto.Y, _alvo.Topo);
        }

        private void Largar()
        {
            _quem = null;
            _alvo = null;
        }
    }
}

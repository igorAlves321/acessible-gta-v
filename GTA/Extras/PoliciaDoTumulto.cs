using System;
using System.Linq;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// O que a polícia faz no tumulto, pela escolha do jogador: nada, vir ao local
    /// (ChamadaDaPolicia), ou vir e prender brigões (PrisaoDeBrigao). Fala quando
    /// ela é chamada, quando chega e cada prisão.
    /// </summary>
    public sealed class PoliciaDoTumulto
    {
        private const int IntervaloMs = 1000;

        /// <summary>No bate-boca ainda não tem o que a polícia fazer.</summary>
        private const int FaseDaPrimeiraChamada = 1;

        /// <summary>Policial a pé até essa distância do ponto da chamada já chegou.</summary>
        private const float ChegouAoPonto = 40f;

        private const float AlcanceDaProcura = 90f;
        private const int EsperaEntrePrisoesMs = 10000;

        private readonly Func<Ped, string> _descrever;
        private readonly ChamadaDaPolicia _chamada = new ChamadaDaPolicia();
        private readonly PrisaoDeBrigao _prisao;
        private readonly Intervalo _intervalo = new Intervalo(IntervaloMs);

        private bool _avisouChamada;
        private bool _avisouRecusa;
        private bool _chegou;
        private int _prisaoAcabouEm;

        /// <param name="descrever">Quem é a pessoa e onde está.</param>
        public PoliciaDoTumulto(Func<Ped, string> descrever)
        {
            _descrever = descrever;
            _prisao = new PrisaoDeBrigao(descrever);
        }

        /// <param name="procurado">Com estrela, a polícia é do jogador: nada de chamada nem de prisão de brigão.</param>
        /// <param name="calado">Não anuncia agora; o que acontece continua acontecendo.</param>
        /// <param name="semComentario">O comentário do tumulto está desligado: só a falha é falada.</param>
        public void Tick(Ped jogador, BrigasDeRua brigas, int fase, PoliciaNoTumulto modo, bool procurado, bool calado,
            bool semComentario, int agora)
        {
            if (!_intervalo.Passou(agora))
                return;

            if (modo == PoliciaNoTumulto.Nenhuma || procurado)
            {
                Desfazer();
                return;
            }

            bool semAnuncio = calado || semComentario;
            Chamar(jogador, brigas, fase, calado, semAnuncio, agora);
            AvisarChegada(jogador, brigas, semAnuncio);

            if (modo == PoliciaNoTumulto.PrendeBrigoes)
                Prender(jogador, brigas, semAnuncio, agora);
            else
                _prisao.Cancelar();
        }

        /// <summary>"polícia a caminho", "polícia prendendo um brigão" e assim por diante.</summary>
        public string Situacao(PoliciaNoTumulto modo, bool procurado)
        {
            if (procurado)
                return Texto.De("a polícia está atrás de você, longe do tumulto");
            if (modo == PoliciaNoTumulto.Nenhuma)
                return Texto.De("polícia não vem");
            if (_prisao.Acontecendo)
                return Texto.De("polícia prendendo um brigão");
            if (_chamada.Ativa)
                return _chegou ? Texto.De("polícia no local") : Texto.De("polícia a caminho");
            return _avisouChamada ? Texto.De("polícia já veio, nova chamada em breve") : Texto.De("polícia ainda não chamada");
        }

        /// <summary>Cancela a chamada e a prisão em andamento.</summary>
        public void Desfazer()
        {
            _chamada.Cancelar();
            _prisao.Cancelar();
            _avisouChamada = false;
            _avisouRecusa = false;
            _chegou = false;
        }

        /// <param name="calado">Cala até a falha: o menu de pausa está aberto.</param>
        /// <param name="semAnuncio">Cala o andamento, mas a falha da chamada ainda é dita.</param>
        private void Chamar(Ped jogador, BrigasDeRua brigas, int fase, bool calado, bool semAnuncio, int agora)
        {
            if (fase < FaseDaPrimeiraChamada || !_chamada.PodeChamar(agora))
                return;

            Briga maisPerto = brigas.Acontecendo
                .OrderBy(b => b.Um.Position.DistanceToSquared(jogador.Position))
                .FirstOrDefault();
            if (maisPerto == null)
                return;

            if (!_chamada.Chamar(jogador, Meio(maisPerto), fase, agora))
            {
                // Uma vez por tumulto: a recusa costuma se repetir, e a fala viraria barulho.
                if (!_avisouRecusa && !calado)
                    Fala.Pedir(Texto.De("A polícia não pôde ser chamada agora."));
                _avisouRecusa = true;
                return;
            }

            _chegou = false;
            if (_avisouChamada)
                return;

            // Só a primeira chamada é falada; as seguintes são a mesma polícia de sempre.
            _avisouChamada = true;
            if (!semAnuncio)
                Fala.Pedir(Texto.De("Polícia chamada pro tumulto. Ela vem pra {0}.",
                    TextoDePosicao.NoChaoAte(_chamada.Ponto)));
        }

        private void AvisarChegada(Ped jogador, BrigasDeRua brigas, bool calado)
        {
            if (_chegou || !_chamada.Ativa)
                return;

            // Policial que já está brigando no tumulto estava lá antes: não é a polícia chamada.
            Ped policial = World.GetNearbyPeds(jogador, AlcanceDaProcura).FirstOrDefault(p =>
                p.Exists() && !p.IsDead && !p.IsInVehicle() && Pessoas.EhDaLei(p) && !brigas.EstaNumaBriga(p)
                && p.Position.DistanceTo(_chamada.Ponto) <= ChegouAoPonto);
            if (policial == null)
                return;

            _chegou = true;
            if (!calado)
                Fala.Pedir(Texto.De("A polícia chegou ao tumulto: {0}.", _descrever(policial)));
        }

        private void Prender(Ped jogador, BrigasDeRua brigas, bool calado, int agora)
        {
            bool estava = _prisao.Acontecendo;
            string resultado = _prisao.Acompanhar(agora);
            if (estava && !_prisao.Acontecendo)
                _prisaoAcabouEm = agora;
            if (resultado != null && !calado)
                Fala.Pedir(resultado);

            if (_prisao.Acontecendo || agora - _prisaoAcabouEm < EsperaEntrePrisoesMs)
                return;

            if (_prisao.Comecar(jogador, brigas, agora) && !calado)
                Fala.Pedir(_prisao.Descrever());
        }

        private static Vector3 Meio(Briga briga) => (briga.Um.Position + briga.Outro.Position) / 2f;
    }
}

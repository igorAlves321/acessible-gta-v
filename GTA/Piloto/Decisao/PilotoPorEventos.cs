using System;
using GTA;

namespace GtaAcessivel
{
    /// <summary>
    /// O ciclo do piloto por eventos. Com o piloto ligado, a cada leitura: o que
    /// mudou no jogo vira evento no diário, e o decisor escolhe o modo de novo. O
    /// modo escolhe o jeito de ir (quem faz). Sem saber o que fazer, o plano B para
    /// e devolve o controle em vez de chutar.
    ///
    /// Quem olha: LeituraDoPiloto.cs. Quem decide: DecisorDoPiloto. Quem faz: as
    /// filhas de JeitoDeIr, cada uma com o seu Modo.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoLeitorMs = 500;

        private readonly Intervalo _vezDoLeitorDoPiloto = new Intervalo(IntervaloDoLeitorMs);
        private RetratoDoJogo _ultimoRetrato;
        private Decisao _ultimaDecisao;

        private void TickLeitorDoPiloto()
        {
            if (!_pilotoLigado)
            {
                _ultimoRetrato = null;
                _ultimaDecisao = null;
                return;
            }

            if (!_vezDoLeitorDoPiloto.Passou(Game.GameTime))
                return;

            RetratoDoJogo agora = LerRetratoDoJogo();
            foreach (EventoDoPiloto evento in DetectorDeEventos.Comparar(_ultimoRetrato, agora))
            {
                DiarioDoPiloto.Viu(evento);
                _jeitoDoPiloto.AoEvento(evento);
            }
            _ultimoRetrato = agora;
            AnotarDecisao(DecisorDoPiloto.Decidir(agora, _config.Direcao.FugirDaPolicia), agora);
        }

        /// <summary>Lê o jogo agora e decide, sem esperar a próxima leitura do tick.</summary>
        private Decisao DecidirAgora()
        {
            RetratoDoJogo retrato = LerRetratoDoJogo();
            Decisao decisao = DecisorDoPiloto.Decidir(retrato, _config.Direcao.FugirDaPolicia);
            AnotarDecisao(decisao, retrato);
            return decisao;
        }

        /// <summary>O diário só ganha linha quando o modo muda: o mesmo modo a cada meio segundo não diz nada.</summary>
        private void AnotarDecisao(Decisao decisao, RetratoDoJogo retrato)
        {
            if (_ultimaDecisao != null && _ultimaDecisao.Modo == decisao.Modo)
                return;

            DiarioDoPiloto.Situacao(retrato.Descrever(Game.Player.Character.Position));
            DiarioDoPiloto.Decidiu(_ultimaDecisao, decisao);
            _ultimaDecisao = decisao;
        }

        /// <summary>O primeiro jeito do modo que serve; se nenhum do modo serve, o primeiro que serve, como antes.</summary>
        private JeitoDeIr EscolherJeito(ModoDoPiloto modo, Vehicle veiculo)
        {
            ModoDoPiloto quemFaz = NomeDoModo.JeitoQueFaz(modo);
            return Array.Find(_jeitosDeIr, j => j.Modo == quemFaz && j.Serve(veiculo))
                ?? Array.Find(_jeitosDeIr, j => j.Serve(veiculo));
        }

        /// <summary>Plano B: não entendeu o que fazer. Não chuta: fica parado, devolve o controle e diz as opções.</summary>
        private void PlanoBDoPiloto(Decisao decisao)
        {
            DiarioDoPiloto.Anotar("plano B: " + decisao.Motivo + ". Controle devolvido.");
            string marcador = NomeDaTeclaDoMod(Acoes.ProximoMarcador);
            string seguir = NomeDaTeclaDoMod(Acoes.SeguirDeLonge);
            string opcoes = marcador != null && seguir != null
                ? " " + Texto.De("{0} escolhe um marcador pra eu ir até ele. {1} segue alguém de longe.", marcador, seguir)
                : "";
            Fala.Pedir(Texto.De("Não entendi o objetivo. Você está no controle.") + opcoes, PrioridadeDaFala.Critica);
        }
    }
}

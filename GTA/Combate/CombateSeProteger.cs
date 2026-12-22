using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Encosta o jogador na proteção sem ele precisar achar a parede certa. Em missão, vai
    /// até o ponto amarelo e encosta ali: apertar o botão um pouco pro lado encosta em outro
    /// lugar, e a missão não anda. Quando o jogo pede pra se proteger, o piloto faz isso ao chegar.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Até aqui o jogo encosta sozinho; mais longe, o piloto leva antes.</summary>
        private const float PertoDaProtecaoM = 3f;

        /// <summary>Ponto amarelo mais longe que isso é outro assunto, e não o lugar de se proteger.</summary>
        private const float PontoDeProtecaoM = 40f;

        private const int EsperaPraEncostarMs = 2500;

        /// <summary>Por quanto tempo o mod segura o botão: num frame só, o jogo pode não ver o aperto.</summary>
        private const int SegurarBotaoDeProtegerMs = 200;

        private enum PassoDaProtecao { Nenhum, PeloJogo, PeloBotao }

        /// <summary>A missão pediu pra se proteger, no objetivo ou na caixa de ajuda.</summary>
        private bool _missaoPedeProtecao;

        private bool _protegerAoChegar;
        private PassoDaProtecao _passoDaProtecao = PassoDaProtecao.Nenhum;
        private int _passoDaProtecaoDesde;

        /// <summary>O outro jeito de encostar, se o primeiro não der.</summary>
        private PassoDaProtecao _passoReserva = PassoDaProtecao.Nenhum;
        private Vector3 _lugarDaProtecao;

        private enum MotivoDaProtecao
        {
            /// <summary>O jogador ou a missão mandou.</summary>
            Pedido,

            /// <summary>Ninguém pediu: se não der, não há o que avisar.</summary>
            Palpite,

            /// <summary>O piloto se protege dos tiros: se não der, a luta segue.</summary>
            Luta,
        }

        private MotivoDaProtecao _motivoDaProtecao;

        private void SeProteger()
        {
            Ped eu = Game.Player.Character;
            if (eu.IsInVehicle() || eu.IsSwimming || Corpo.NoAr(eu))
            {
                Fala.Pedir(Texto.De("Fique em pé no chão pra se proteger."));
                return;
            }

            Blip ponto = PontoDeProtecao();
            float distancia = ponto == null ? 0f : Geometria.Distancia2D(eu.Position, ponto.Position);
            if (distancia <= PertoDaProtecaoM)
            {
                Encostar();
                return;
            }

            if (_pilotoLigado)
            {
                _protegerAoChegar = true;
                return;
            }

            SeguirMarcador(ponto, NomeDoMarcador(ponto));
            _bipeEhDoObjetivo = true;
            LigarPiloto();
            _protegerAoChegar = _pilotoLigado;
            _pilotoEsperaObjetivo = _pilotoLigado;
        }

        /// <summary>O piloto a pé terminou: se era pra se proteger, encosta.</summary>
        private void ProtegerSeChegou()
        {
            bool eraPraProteger = _protegerAoChegar || _missaoPedeProtecao;
            _protegerAoChegar = false;
            if (eraPraProteger && PertoDoPontoDeProtecao())
                Encostar();
        }

        private bool PertoDoPontoDeProtecao()
        {
            Blip ponto = PontoDeProtecao();
            return ponto != null
                && Geometria.Distancia2D(Game.Player.Character.Position, ponto.Position) <= PertoDaProtecaoM;
        }

        /// <summary>O ponto amarelo da missão mais perto, ou null.</summary>
        private Blip PontoDeProtecao()
        {
            if (!Game.IsMissionActive)
                return null;

            List<Blip> pontos = MarcadoresDaCor(CorDoObjetivo.Amarelo)
                .FindAll(ponto => ponto.Entity == null);
            return pontos.Count > 0
                && Geometria.Distancia2D(Game.Player.Character.Position, pontos[0].Position) <= PontoDeProtecaoM
                    ? pontos[0]
                    : null;
        }

        private void Encostar(MotivoDaProtecao motivo = MotivoDaProtecao.Pedido) =>
            Encostar(PontoDeProtecao()?.Position ?? Game.Player.Character.Position, motivo);

        private void Encostar(Vector3 lugar, MotivoDaProtecao motivo)
        {
            _motivoDaProtecao = motivo;
            _lugarDaProtecao = lugar;

            // No ponto da missão, só o botão conta: com a ordem do mod o corpo encosta, mas
            // a missão não aceita e fica esperando o jogador se proteger (a bomba do Prólogo).
            if (motivo != MotivoDaProtecao.Luta && PertoDoPontoDeProtecao())
                IrProPasso(PassoDaProtecao.PeloBotao, PassoDaProtecao.PeloJogo);
            else
                IrProPasso(PassoDaProtecao.PeloJogo, PassoDaProtecao.PeloBotao);
        }

        private void IrProPasso(PassoDaProtecao passo, PassoDaProtecao reserva)
        {
            _passoDaProtecao = passo;
            _passoReserva = reserva;
            _passoDaProtecaoDesde = Game.GameTime;

            Ped eu = Game.Player.Character;
            if (passo == PassoDaProtecao.PeloBotao)
                eu.Task.ClearAll();
            else if (passo == PassoDaProtecao.PeloJogo)
                // Sem fim de tempo, sem espiar nem atirar sozinho: quem decide sair é o jogador.
                Function.Call(Hash.TASK_PUT_PED_DIRECTLY_INTO_COVER, eu, _lugarDaProtecao.X, _lugarDaProtecao.Y,
                    _lugarDaProtecao.Z, -1, false, 0f, false, false, 0, false);
        }

        /// <summary>Aperta o botão como o jogador faria, se é a vez dele, e confere se encostou. Se não deu, tenta do outro jeito.</summary>
        private void TickSeProteger()
        {
            if (_passoDaProtecao == PassoDaProtecao.Nenhum)
                return;

            Ped eu = Game.Player.Character;
            int passou = Game.GameTime - _passoDaProtecaoDesde;
            if (eu.IsInCover)
            {
                Log.Info($"Proteção: encostou, {_passoDaProtecao}.");
                _passoDaProtecao = PassoDaProtecao.Nenhum;
                // Na luta ele encosta várias vezes, e repetir isso cobriria o aviso de inimigo.
                if (_motivoDaProtecao != MotivoDaProtecao.Luta)
                    Fala.Pedir(Texto.De("Protegido. Não mexa no analógico nem ande, e espere."), PrioridadeDaFala.Importante);
                return;
            }

            if (_passoDaProtecao == PassoDaProtecao.PeloBotao && passou <= SegurarBotaoDeProtegerMs)
                Game.SetControlValueNormalized(Control.Cover, 1f);

            if (eu.IsDead || passou >= EsperaPraEncostarMs)
                PassarDePasso(eu);
        }

        private void PassarDePasso(Ped eu)
        {
            if (!eu.IsDead && _passoReserva != PassoDaProtecao.Nenhum)
            {
                IrProPasso(_passoReserva, PassoDaProtecao.Nenhum);
                return;
            }

            _passoDaProtecao = PassoDaProtecao.Nenhum;
            if (eu.IsDead)
                return;

            Log.Info("Proteção: não encostou nem pelo jogo nem pelo botão.");
            if (_motivoDaProtecao != MotivoDaProtecao.Pedido)
                return;

            string botao = TeclaDoJogo.TentarDoJogador(Control.Cover, out string nome) ? nome : Texto.De("(uma tecla)");
            Fala.Pedir(Texto.De("Não consegui encostar. Ande até a parede ou a caixa e aperte {0}.", botao),
                PrioridadeDaFala.Critica);
        }
    }
}

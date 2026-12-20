using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Guia debaixo d'água, nadando ou de submarino.
    ///
    /// - Ctrl+NumPad 9, um toque: profundidade, distância do fundo, ar que sobra e
    ///   onde fica o alvo (marcador seguido, waypoint ou objetivo), com a altura.
    /// - Ctrl+NumPad 9, dois toques: liga ou desliga o bipe que guia até o alvo.
    /// - Sozinho: avisa o ar (metade, um quarto, acabando), o fundo chegando perto e,
    ///   no submarino, a profundidade de 5 em 5 metros e quando passa do limite dele.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDoGuiaNaAguaMs = 500;
        private const int IntervaloDoFundoMs = 1000;
        private const int JanelaDoToqueDuploNaAguaMs = 350;

        /// <summary>Nadando, o AvisoDeProfundidade já fala de 2 em 2 metros. O submarino desce rápido: 5 em 5.</summary>
        private const int MetrosEntreFalasNoSubmarino = 5;

        // O fundo perto: avisa abaixo de um, e só de novo depois de se afastar além do outro.
        private const float FundoPertoM = 4f;
        private const float FundoLongeDeNovoM = 8f;

        private const int SemAlvoNaAguaMs = 1000;

        /// <summary>
        /// O limite de profundidade é dos submarinos novos do jogo. Não se sabe o que o do
        /// modo história responde: na superfície ele não vale, e cada mudança vai pro log.
        /// </summary>
        private const float FundoPraLimiteDoSubmarinoM = 10f;

        /// <summary>Tão perto assim, em linha reta, já chegou no alvo.</summary>
        private const float ChegadaNaAguaM = 3f;

        private readonly Intervalo _guiaNaAgua = new Intervalo(IntervaloDoGuiaNaAguaMs);
        private readonly Intervalo _leituraDoFundo = new Intervalo(IntervaloDoFundoMs);
        private readonly ArDoMergulho _arDoMergulho = new ArDoMergulho();
        private bool _bipeNaAgua;
        private bool _estavaNaAgua;
        private bool _avisouFundoPerto;
        private bool _avisouLimiteDoSubmarino;
        private int _profundidadeDoSubmarino = SemProfundidadeFalada;
        private int _proximoBipeNaAgua;
        private bool _temToqueNaAgua;
        private int _ultimoToqueNaAgua;

        private void TickGuiaNaAgua()
        {
            if (Game.IsPaused)
                return;

            Ped eu = Game.Player.Character;
            Vehicle submarino = null;
            bool naAgua = eu.Exists() && !eu.IsDead && LeituraDaAgua.Mergulhando(eu, out submarino);
            if (!naAgua)
            {
                if (_estavaNaAgua)
                    SairDaAgua();
                return;
            }

            _estavaNaAgua = true;
            if (_bipeNaAgua)
                BiparNaAgua(eu, Relogio.Agora);

            if (!_guiaNaAgua.Passou(Game.GameTime))
                return;

            if (submarino == null)
                AvisarAr();
            else
                AvisarSubmarino(submarino);
            if (_leituraDoFundo.Passou(Game.GameTime))
                AvisarFundoPerto(Corpo.De(eu));
        }

        private void SairDaAgua()
        {
            _estavaNaAgua = false;
            _arDoMergulho.Reiniciar();
            _avisouFundoPerto = false;
            _avisouLimiteDoSubmarino = false;
            _profundidadeDoSubmarino = SemProfundidadeFalada;
        }

        private void AvisarAr()
        {
            string aviso = _arDoMergulho.Atualizar();
            if (aviso != null)
                Fala.Pedir(aviso, _arDoMergulho.Critico ? PrioridadeDaFala.Critica : PrioridadeDaFala.Informativa);
        }

        private void AvisarSubmarino(Vehicle submarino)
        {
            bool temProfundidade = LeituraDaAgua.TentarProfundidade(submarino.Position, out float profundidade);
            bool alemDoLimite = temProfundidade && profundidade >= FundoPraLimiteDoSubmarinoM
                && Function.Call<bool>(Hash.GET_SUBMARINE_IS_UNDER_DESIGN_DEPTH, submarino);
            if (alemDoLimite != _avisouLimiteDoSubmarino)
            {
                _avisouLimiteDoSubmarino = alemDoLimite;
                Log.Info("Submarino: limite de profundidade " + (alemDoLimite ? "passado" : "de volta") + " a "
                    + profundidade.ToString("F0") + " m.");
                Fala.Pedir(alemDoLimite
                    ? Texto.De("Fundo demais pro submarino. Suba.")
                    : Texto.De("Profundidade segura de novo."), alemDoLimite ? PrioridadeDaFala.Critica : PrioridadeDaFala.Informativa);
            }

            if (!temProfundidade)
                return;

            int metros = (int)Math.Round(profundidade);
            bool primeira = _profundidadeDoSubmarino == SemProfundidadeFalada;
            if (metros < 1 && primeira)
                return;
            if (!primeira && Math.Abs(metros - _profundidadeDoSubmarino) < MetrosEntreFalasNoSubmarino)
                return;

            _profundidadeDoSubmarino = metros;
            Fala.Pedir(metros < 1 ? Texto.De("Na superfície.") : Texto.De("{0} de profundidade.", TextoDeDistancia.Metros(metros)));
        }

        private void AvisarFundoPerto(Entity quem)
        {
            if (!LeituraDaAgua.TentarDistanciaDoFundo(quem, out float fundo))
                return;

            if (!_avisouFundoPerto && fundo <= FundoPertoM)
            {
                _avisouFundoPerto = true;
                Fala.Pedir(Texto.De("Fundo a {0}.", TextoDeDistancia.Metros(fundo)));
            }
            else if (_avisouFundoPerto && fundo >= FundoLongeDeNovoM)
                _avisouFundoPerto = false;
        }

        /// <summary>Ctrl+NumPad 9. Um toque: como está o mergulho. Dois toques: bipe até o alvo.</summary>
        private void GuiaNaAguaNaTecla()
        {
            int agora = Relogio.Agora;
            bool toqueDuplo = _temToqueNaAgua && agora - _ultimoToqueNaAgua <= JanelaDoToqueDuploNaAguaMs;
            if (!toqueDuplo)
            {
                _temToqueNaAgua = true;
                _ultimoToqueNaAgua = agora;
                FalarGuiaNaAgua();
                return;
            }

            _temToqueNaAgua = false;
            AlternarBipeNaAgua();
        }

        private void AlternarBipeNaAgua()
        {
            _bipeNaAgua = !_bipeNaAgua;
            _proximoBipeNaAgua = 0;
            if (!_bipeNaAgua)
            {
                Fala.Pedir(Texto.De("Bipe na água desligado."));
                return;
            }

            Tons.TentarDeNovo();
            Fala.Pedir(TentarAlvoNaAgua(out _, out string nome, out _)
                ? Texto.De("Bipe na água ligado, até {0}.", nome)
                : Texto.De("Bipe na água ligado. Escolha um marcador com NumPad Mais ou marque um waypoint."));
        }

        private void FalarGuiaNaAgua()
        {
            Ped eu = Game.Player.Character;
            if (!eu.Exists() || !LeituraDaAgua.Mergulhando(eu, out Vehicle submarino))
            {
                Fala.Pedir(Texto.De("Você não está debaixo d'água."));
                return;
            }

            Entity quem = Corpo.De(eu);
            var partes = new List<string>();
            if (LeituraDaAgua.TentarProfundidade(quem.Position, out float profundidade))
                partes.Add(Texto.De("{0} de profundidade.", TextoDeDistancia.Metros(Math.Max(0f, profundidade))));
            if (LeituraDaAgua.TentarDistanciaDoFundo(quem, out float fundo))
                partes.Add(Texto.De("Fundo a {0}.", TextoDeDistancia.Metros(fundo)));

            string ar = submarino == null ? _arDoMergulho.Descrever() : null;
            if (ar != null)
                partes.Add(ar + ".");
            if (submarino != null && _avisouLimiteDoSubmarino)
                partes.Add(Texto.De("Fundo demais pro submarino."));

            partes.Add(TentarAlvoNaAgua(out Vector3 alvo, out string nome, out bool temAltura)
                ? Texto.De("{0}: {1}.", nome, DescreverAlvoNaAgua(quem, alvo, temAltura))
                : Texto.De("Sem alvo. Escolha um marcador com NumPad Mais."));
            Fala.Pedir(string.Join(" ", partes));
        }

        /// <summary>"40 metros, à frente pela esquerda, 12 metros abaixo".</summary>
        private static string DescreverAlvoNaAgua(Entity quem, Vector3 alvo, bool temAltura)
        {
            Geometria.LadoDoAlvo(quem, alvo, out float frente, out float direita);
            string texto = TextoDeDistancia.MetrosOuQuilometros(Geometria.Distancia2D(quem.Position, alvo))
                + ", " + Bussola.LadoRelativo(frente, direita);
            float desnivel = alvo.Z - quem.Position.Z;
            if (!temAltura || Math.Abs(desnivel) < BipeNaAgua.DesnivelQueImportaM)
                return texto;

            string metros = TextoDeDistancia.Metros(Math.Abs(desnivel));
            return texto + ", " + (desnivel > 0f ? Texto.De("{0} acima", metros) : Texto.De("{0} abaixo", metros));
        }

        private void BiparNaAgua(Ped eu, int agora)
        {
            if (agora < _proximoBipeNaAgua)
                return;
            if (!TentarAlvoNaAgua(out Vector3 alvo, out string nome, out bool temAltura))
            {
                // Sem alvo, procurar todo frame pesaria à toa: olha de novo daqui a pouco.
                _proximoBipeNaAgua = agora + SemAlvoNaAguaMs;
                return;
            }

            Entity quem = Corpo.De(eu);
            float distancia = temAltura ? quem.Position.DistanceTo(alvo) : Geometria.Distancia2D(quem.Position, alvo);
            if (distancia <= ChegadaNaAguaM)
            {
                _bipeNaAgua = false;
                Fala.Pedir(Texto.De("Você chegou em {0}. Bipe na água desligado.", nome), PrioridadeDaFala.Critica);
                return;
            }

            Geometria.LadoDoAlvo(quem, alvo, out float frente, out float direita);
            float total = (float)Math.Sqrt(frente * frente + direita * direita);
            float lado = total < 0.01f ? 0f : Numeros.Limitar(direita / total, -1f, 1f);
            BipeNaAgua.Tocar(lado, frente < 0f, temAltura ? alvo.Z - quem.Position.Z : 0f);
            _proximoBipeNaAgua = agora + BipeNaAgua.IntervaloMs(distancia);
        }

        /// <summary>
        /// O marcador seguido, o waypoint ou o marcador mais perto da cor do objetivo.
        /// O waypoint não tem altura de verdade (o jogo dá a do chão ou zero).
        /// </summary>
        private bool TentarAlvoNaAgua(out Vector3 alvo, out string nome, out bool temAltura)
        {
            if (_marcadorSeguido != null && _marcadorSeguido.Exists())
            {
                alvo = _marcadorSeguido.Position;
                nome = _nomeDoMarcadorSeguido ?? NomeDoMarcador(_marcadorSeguido);
                temAltura = true;
                return true;
            }

            if (Game.IsWaypointActive)
            {
                alvo = World.WaypointPosition;
                nome = Texto.De("Waypoint");
                temAltura = false;
                return true;
            }

            List<Blip> doObjetivo = MarcadoresDaCor(_corDoObjetivo);
            if (_corDoObjetivo != CorDoObjetivo.Nenhuma && doObjetivo.Count > 0)
            {
                alvo = doObjetivo[0].Position;
                nome = NomeDoMarcador(doObjetivo[0]);
                temAltura = true;
                return true;
            }

            alvo = Vector3.Zero;
            nome = null;
            temAltura = false;
            return false;
        }
    }
}

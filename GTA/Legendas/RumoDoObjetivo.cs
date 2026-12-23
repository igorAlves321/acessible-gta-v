using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GtaAcessivel
{
    /// <summary>
    /// Onde fica o alvo do objetivo da missão, do jeito que quem enxerga vê no mapa e
    /// na tela: "Lamar, 12 metros, à frente pela direita. Ande com W e D."
    ///
    /// O jogo pinta o nome do alvo no objetivo com a mesma cor do marcador dele
    /// ("Vá até ~y~Lamar~s~", marcador amarelo). O mod guarda a cor do último
    /// objetivo e procura os marcadores dessa cor no mapa.
    ///
    /// - Sozinho: logo depois de ler um objetivo novo, diz onde fica o alvo.
    /// - Ctrl+NumPad ponto: diz de novo, na hora.
    ///
    /// O lado segue o que as teclas de andar fazem: a pé, a câmera (W leva pra onde
    /// ela olha); no veículo, a frente dele.
    /// </summary>
    public partial class ModPrincipal
    {
        // O marcador costuma aparecer um pouco depois do texto do objetivo.
        private const int EsperaPeloMarcadorMs = 1500;

        // Sem marcador na primeira olhada, tenta mais algumas vezes antes de desistir calado.
        private const int TentativasPeloMarcador = 3;

        // Cena ou o jogo mandando no personagem: a fala espera, mas não pra sempre.
        private const int EsperaMaximaPeloControleMs = 20000;

        // Perto, a altura muda o caminho (escada, outro andar). Longe, só atrapalha.
        private const float PertoPraFalarAltura = 100f;

        // Menos que isso de altura é o mesmo andar; não vale a fala.
        private const float DesnivelQueImporta = 3f;

        // Perto assim de um veículo do objetivo, vale dizer a tecla de entrar.
        private const float PertoPraEntrar = 30f;

        // Lado do LadoRelativo, de -1 a 1: acima disso conta como pra aquele lado.
        private const float LadoQueConta = 0.38f; // seno de 22,5 graus

        /// <summary>O último objetivo lido, sem os códigos, ou null.</summary>
        private string _textoDoObjetivo;
        private CorDoObjetivo _corDoObjetivo = CorDoObjetivo.Nenhuma;
        private bool _rumoDoObjetivoPendente;
        private int _rumoDoObjetivoEm;
        private int _rumoDoObjetivoDesde;
        private int _tentativasDoRumo;

        /// <summary>Chamado ao ler um objetivo: guarda a cor do alvo e marca a fala de onde ele fica.</summary>
        private void AnotarObjetivo(string cru)
        {
            CorDoObjetivo cor = TextoCruDoJogo.CorDoAlvoDoObjetivo(cru);
            if (cor == CorDoObjetivo.Nenhuma)
                return;

            _corDoObjetivo = cor;
            _objetivoSoMirar = TextoCruDoJogo.MandaSoMirar(cru);
            _objetivoDeAtirar = TextoCruDoJogo.MandaAtirar(cru);
            _objetivoDeSeguir = TextoCruDoJogo.MandaSeguir(cru);
            _objetivoDePegar = TextoCruDoJogo.MandaPegar(cru);
            _objetivoTemPressa = TextoCruDoJogo.PedePressa(cru);
            _objetivoDeDespistar = TextoCruDoJogo.MandaDespistarAPolicia(cru);
            if (!Legendas.FalarOndeFicaOObjetivo || !Legendas.LerObjetivos)
                return;

            _rumoDoObjetivoPendente = true;
            _rumoDoObjetivoDesde = Relogio.Agora;
            _rumoDoObjetivoEm = Relogio.Agora + EsperaPeloMarcadorMs;
            _tentativasDoRumo = 0;
        }

        private void TickRumoDoObjetivo()
        {
            if (!_rumoDoObjetivoPendente || MenuDePausaAberto || Relogio.Agora < _rumoDoObjetivoEm)
                return;

            if (MomentoDoJogo.JogoNoControle || Game.IsLoading || Game.IsPaused)
            {
                // Depois da cena, quem enxerga olha o mapa: a fala vem quando o jogador volta a mexer.
                if (Relogio.Agora - _rumoDoObjetivoDesde > EsperaMaximaPeloControleMs)
                    _rumoDoObjetivoPendente = false;
                return;
            }

            List<Blip> alvos = MarcadoresDaCor(_corDoObjetivo);
            if (alvos.Count > 0)
            {
                _rumoDoObjetivoPendente = false;
                DizerOndeFicaOAlvo(alvos, "");
                return;
            }

            _tentativasDoRumo++;
            _rumoDoObjetivoEm = Relogio.Agora + EsperaPeloMarcadorMs;
            if (_tentativasDoRumo >= TentativasPeloMarcador)
            {
                _rumoDoObjetivoPendente = false;
                Log.Info("Objetivo: nenhum marcador " + _corDoObjetivo + " no mapa depois do objetivo.");
            }
        }

        /// <summary>Diz onde o alvo está e o que fazer com ele, e liga o bipe até ele.</summary>
        private void DizerOndeFicaOAlvo(List<Blip> alvos, string antes)
        {
            AnotarDestinosDitos(alvos);
            Log.Info("Objetivo: alvo " + _corDoObjetivo + ", cor na tela " + MarcadorDeAmigo.CorNaTela(alvos[0]) + ".");
            bool bipando = BiparAteOObjetivo(alvos[0], _corDoObjetivo);
            string sigaOBipe = bipando
                ? " " + Texto.De("Siga o bipe.") + AvisoDeParedeAte(alvos[0])
                : "";
            Fala.Pedir(antes + DescreverAlvos(alvos, _corDoObjetivo) + sigaOBipe + ComoAgirNoAlvo(alvos[0], _corDoObjetivo));
            if (bipando)
                ContinuarProObjetivo(alvos[0]);
        }

        /// <summary>Ctrl+NumPad ponto: qual é o objetivo e onde fica o alvo dele agora.</summary>
        private void FalarOndeFicaOObjetivo()
        {
            string motivo = MomentoDoJogo.MotivoPraNaoAgir();
            if (motivo != null)
            {
                Fala.Pedir(motivo);
                return;
            }

            _rumoDoObjetivoPendente = false;
            string objetivo = _textoDoObjetivo == null ? "" : Texto.De("Objetivo agora: {0}", _textoDoObjetivo) + " ";
            if (_corDoObjetivo != CorDoObjetivo.Nenhuma)
            {
                List<Blip> daCor = MarcadoresDaCor(_corDoObjetivo);
                if (daCor.Count > 0)
                {
                    Fala.Pedir(objetivo + DescreverAlvos(daCor, _corDoObjetivo) + AvisoDeParedeAte(daCor[0]));
                    return;
                }
            }

            // Sem objetivo lido, ou o alvo dele sumiu: a cor que quem enxerga procuraria primeiro no mapa.
            foreach (CorDoObjetivo cor in new[] { CorDoObjetivo.Amarelo, CorDoObjetivo.Azul, CorDoObjetivo.Vermelho, CorDoObjetivo.Verde })
            {
                List<Blip> alvos = MarcadoresDaCor(cor);
                if (alvos.Count > 0)
                {
                    Fala.Pedir(objetivo + DescreverAlvos(alvos, cor) + AvisoDeParedeAte(alvos[0]));
                    return;
                }
            }

            Fala.Pedir(objetivo + Texto.De("Nenhum marcador de objetivo no mapa."));
        }

        /// <summary>Os marcadores da cor que o jogador vê no mapa, do mais perto pro mais longe.</summary>
        private static List<Blip> MarcadoresDaCor(CorDoObjetivo cor)
        {
            var alvos = new List<Blip>();
            Ped jogador = Game.Player.Character;
            Vector3 aqui = jogador.Position;

            foreach (Blip marcador in World.GetAllBlips())
            {
                if (marcador == null || !marcador.Exists() || CorDoMarcador(marcador) != cor)
                    continue;
                if (ExibicaoDoMarcador.Escondido(marcador) || marcador.Alpha == 0)
                    continue;

                // O do próprio jogador e o do veículo em que ele já está não são pra onde ir.
                Entity dono = marcador.Entity;
                if (dono != null && (dono.Handle == jogador.Handle || dono.Handle == Corpo.De(jogador).Handle))
                    continue;

                alvos.Add(marcador);
            }

            alvos.Sort((a, b) => Geometria.Distancia2D(aqui, a.Position).CompareTo(Geometria.Distancia2D(aqui, b.Position)));
            return alvos;
        }

        /// <summary>A cor que o jogador vê: a de um amigo é azul, mesmo guardada como vermelha.</summary>
        private static CorDoObjetivo CorDoMarcador(Blip marcador)
        {
            CorDoObjetivo cor = CorDoMarcador(marcador.Color);
            return cor == CorDoObjetivo.Vermelho && MarcadorDeAmigo.Eh(marcador) ? CorDoObjetivo.Azul : cor;
        }

        /// <summary>A família de cor do marcador: o jogo tem vários números pro mesmo amarelo, azul, vermelho e verde.</summary>
        private static CorDoObjetivo CorDoMarcador(BlipColor cor)
        {
            if (DetectorDeMarcadasDeVermelho.EhVermelho(cor))
                return CorDoObjetivo.Vermelho;

            switch (cor)
            {
                case BlipColor.Yellow:
                case BlipColor.Yellow2:
                case BlipColor.Yellow3:
                case BlipColor.Yellow4:
                case BlipColor.Yellow5:
                case BlipColor.Yellow6:
                    return CorDoObjetivo.Amarelo;
                case BlipColor.Blue:
                case BlipColor.Blue2:
                case BlipColor.Blue3:
                case BlipColor.Blue4:
                case BlipColor.Blue5:
                case BlipColor.Blue6:
                case BlipColor.Blue7:
                    return CorDoObjetivo.Azul;
                case BlipColor.Green:
                case BlipColor.Green2:
                    return CorDoObjetivo.Verde;
                default:
                    return CorDoObjetivo.Nenhuma;
            }
        }

        /// <summary>"3 marcadores vermelhos. O mais perto: Homem, 20 metros, à esquerda. Ande com A."</summary>
        private static string DescreverAlvos(List<Blip> alvos, CorDoObjetivo cor)
        {
            string oMaisPerto = DescreverAlvo(alvos[0]);
            return alvos.Count == 1
                ? oMaisPerto
                : Texto.De("{0} marcadores {1}. O mais perto: {2}", alvos.Count, CorNoPlural(cor), oMaisPerto);
        }

        private static string DescreverAlvo(Blip marcador)
        {
            Ped jogador = Game.Player.Character;
            Vehicle meuVeiculo = Veiculos.AtualDe(jogador);
            Vector3 alvo = marcador.Position;

            // A pé, W leva pra onde a câmera olha; no veículo, pra frente dele.
            Vector3 de = meuVeiculo != null ? meuVeiculo.Position : jogador.Position;
            Vector3 adiante = meuVeiculo != null ? meuVeiculo.ForwardVector : GameplayCamera.Direction;
            Geometria.LadoDoAlvo(de, adiante, alvo, out float frente, out float direita);

            float distancia = Geometria.Distancia2D(de, alvo);
            string texto = NomeDoMarcador(marcador) + ", " + TextoDeDistancia.MetrosOuQuilometros(distancia)
                + ", " + Bussola.LadoRelativo(frente, direita) + AlturaDoAlvo(de, alvo, distancia) + ".";

            string teclas = meuVeiculo != null ? TeclasNoVeiculo(frente, direita) : TeclasAPe(frente, direita);
            if (teclas != null)
                texto += " " + teclas;

            string entrar = ComoEntrar(marcador, meuVeiculo, distancia);
            if (entrar != null)
                texto += " " + entrar;

            return texto;
        }

        private static string AlturaDoAlvo(Vector3 de, Vector3 alvo, float distancia)
        {
            float desnivel = alvo.Z - de.Z;
            if (distancia > PertoPraFalarAltura || Math.Abs(desnivel) < DesnivelQueImporta)
                return "";
            return ", " + (desnivel > 0f ? Texto.De("acima") : Texto.De("abaixo"));
        }

        /// <summary>"Ande com W e D." pelas teclas de andar que estão no jogo agora. Null se o jogo não diz a tecla.</summary>
        private static string TeclasAPe(float frente, float direita)
        {
            var controles = new List<Control>();
            if (frente > LadoQueConta)
                controles.Add(Control.MoveUpOnly);
            else if (frente < -LadoQueConta)
                controles.Add(Control.MoveDownOnly);
            if (direita > LadoQueConta)
                controles.Add(Control.MoveRightOnly);
            else if (direita < -LadoQueConta)
                controles.Add(Control.MoveLeftOnly);

            string teclas = TeclasJuntas(controles);
            return teclas == null ? null : Texto.De("Ande com {0}.", teclas);
        }

        /// <summary>"Acelere com W.", "Vire com D." ou "Dê meia-volta.". Null se o jogo não diz a tecla.</summary>
        private static string TeclasNoVeiculo(float frente, float direita)
        {
            if (frente < -LadoQueConta && Math.Abs(direita) <= LadoQueConta)
                return Texto.De("Dê meia-volta.");

            if (Math.Abs(direita) > LadoQueConta)
            {
                string vira = TeclasJuntas(new List<Control> { direita > 0f ? Control.VehicleMoveRightOnly : Control.VehicleMoveLeftOnly });
                return vira == null ? null : Texto.De("Vire com {0}.", vira);
            }

            string acelera = TeclasJuntas(new List<Control> { Control.VehicleAccelerate });
            return acelera == null ? null : Texto.De("Acelere com {0}.", acelera);
        }

        /// <summary>"Pra entrar, chegue perto e aperte F." quando o alvo é um veículo perto e o jogador está a pé.</summary>
        private static string ComoEntrar(Blip marcador, Vehicle meuVeiculo, float distancia)
        {
            if (meuVeiculo != null || distancia > PertoPraEntrar || !(marcador.Entity is Vehicle veiculo) || !veiculo.Exists())
                return null;

            return TeclaDoJogo.TentarDoJogador(Control.Enter, out string tecla)
                ? Texto.De("Pra entrar, chegue perto e aperte {0}.", tecla)
                : null;
        }

        /// <summary>"W e D", ou null se o jogo não diz alguma das teclas (no controle, por exemplo).</summary>
        private static string TeclasJuntas(List<Control> controles)
        {
            if (controles.Count == 0 || !ControlesDoJogador.NoTecladoEMouse())
                return null;

            var nomes = new List<string>();
            foreach (Control controle in controles)
            {
                if (!TeclaDoJogo.TentarDoJogador(controle, out string tecla))
                    return null;
                nomes.Add(tecla);
            }

            return nomes.Count == 1 ? nomes[0] : Texto.De("{0} e {1}", nomes[0], nomes[1]);
        }

        private static string CorNoPlural(CorDoObjetivo cor)
        {
            switch (cor)
            {
                case CorDoObjetivo.Amarelo: return Texto.De("amarelos");
                case CorDoObjetivo.Azul: return Texto.De("azuis");
                case CorDoObjetivo.Vermelho: return Texto.De("vermelhos");
                default: return Texto.De("verdes");
            }
        }
    }
}

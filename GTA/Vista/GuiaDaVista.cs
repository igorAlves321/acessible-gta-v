using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>Câmeras em que o jogador olha pra achar algo, e não pra andar.</summary>
    internal enum CameraDeOlhar
    {
        Nenhuma,

        /// <summary>O app de câmera do celular (fotos das missões).</summary>
        Celular,

        /// <summary>Luneta ou binóculo, mirando em primeira pessoa.</summary>
        Luneta,

        /// <summary>Uma câmera da própria missão com o jogador no controle: a do helicóptero, a dos óculos.</summary>
        DaMissao,
    }

    /// <summary>
    /// Guia até o alvo de missão nas câmeras de olhar. Ao abrir uma delas, diz
    /// pra que lado da tela está o alvo marcado pelo jogo ("Alvo vermelho à
    /// esquerda, abaixo"). Enquanto ela está aberta, um tom curto mostra o lado
    /// (no fone) e a altura (a nota sobe com o alvo acima). Quando o alvo chega no
    /// centro, toca outro tom e diz quem é: "Alvo no centro: Homem, parado, 80 metros."
    ///
    /// Só serve pra alvo que o jogo marca no mapa. Coisa sem marcador fica com o
    /// Ctrl+NumPad 8.
    /// </summary>
    public partial class ModPrincipal
    {
        private const string ScriptDaCameraDoCelular = "appcamera";

        // Valor do GET_RENDERING_CAM quando a câmera é a de sempre, do jogo.
        private const int SemCameraDeScript = -1;

        // A câmera acabou de abrir: espera ela parar de girar antes de dizer onde está o alvo.
        private const int EsperaAoAbrirMs = 600;

        // Ler os marcadores do mapa todo frame é caro; a posição de cada alvo é lida no passo do guia.
        private const int ReleituraDosAlvosMs = 1000;
        private const int PassoDoGuiaMs = 300;

        // Alvo marcado mais longe que isso não aparece na tela de jeito nenhum.
        private const float AlcanceDoGuiaM = 600f;

        // Fração da metade da tela, de cima a baixo, que conta como centro pro guia (com zoom, encolhe junto).
        private const float FracaoDoCentroDoGuia = 0.08f;

        // Pra sair do centro precisa se afastar um pouco mais do que pra entrar, senão o aviso pisca.
        private const float FolgaPraSairDoCentro = 1.5f;

        // Tons: nota do meio da tela e quanto ela sobe ou desce até a borda (uma oitava).
        private const float NotaDoMeioHz = 660f;
        private const float NotaMinimaHz = 330f;
        private const float NotaMaximaHz = 1320f;
        private const float DuracaoDoTomS = 0.05f;
        private const float NotaDoCentroHz = 1046f;
        private const float DuracaoDoTomDoCentroS = 0.08f;

        private readonly Intervalo _passoDoGuia = new Intervalo(PassoDoGuiaMs);
        private readonly Intervalo _releituraDosAlvos = new Intervalo(ReleituraDosAlvosMs);
        private readonly List<Blip> _alvosDoGuia = new List<Blip>();
        private int _hashDaCameraDoCelular;
        private CameraDeOlhar _cameraDeOlhar = CameraDeOlhar.Nenhuma;
        private int _cameraDeOlharDesde;
        private bool _ondeAlvoDito;
        private bool _termicaDita;
        private int _alvoNoCentro;

        private ConfiguracaoDaVista Vista => _config.Vista;

        private void TickGuiaDaVista(int agora)
        {
            CameraDeOlhar camera = Vista.GuiarAteOAlvo && !MenuDePausaAberto && !Game.IsPaused && !Game.IsLoading
                ? CameraDeOlharAgora()
                : CameraDeOlhar.Nenhuma;

            if (camera != _cameraDeOlhar)
                TrocarCameraDeOlhar(camera, agora);
            if (camera == CameraDeOlhar.Nenhuma || agora - _cameraDeOlharDesde < EsperaAoAbrirMs)
                return;

            if (_releituraDosAlvos.Passou(agora))
                LerAlvosDoGuia();
            if (_passoDoGuia.Passou(agora))
                GuiarUmPasso();
        }

        private CameraDeOlhar CameraDeOlharAgora()
        {
            if (_hashDaCameraDoCelular == 0)
                _hashDaCameraDoCelular = Game.GenerateHash(ScriptDaCameraDoCelular);

            if (ScriptRodando(_hashDaCameraDoCelular))
                return CameraDeOlhar.Celular;
            if (Function.Call<bool>(Hash.IS_FIRST_PERSON_AIM_CAM_ACTIVE))
                return CameraDeOlhar.Luneta;

            // Câmera de script com o jogador sem controle é cena, não câmera de olhar.
            bool cameraDeScript = Function.Call<int>(Hash.GET_RENDERING_CAM) != SemCameraDeScript;
            return cameraDeScript && !MomentoDoJogo.JogoNoControle ? CameraDeOlhar.DaMissao : CameraDeOlhar.Nenhuma;
        }

        private void TrocarCameraDeOlhar(CameraDeOlhar camera, int agora)
        {
            _cameraDeOlhar = camera;
            _cameraDeOlharDesde = agora;
            _ondeAlvoDito = false;
            _termicaDita = false;
            _alvoNoCentro = 0;
            _alvosDoGuia.Clear();
            _releituraDosAlvos.Reiniciar(agora - ReleituraDosAlvosMs);

            // O celular já diz "Câmera" ao abrir o app, e a luneta é a mira de sempre.
            if (camera == CameraDeOlhar.DaMissao)
                Fala.Pedir(Texto.De("Câmera da missão."));
        }

        /// <summary>Os marcadores de objetivo que a câmera pode mostrar.</summary>
        private void LerAlvosDoGuia()
        {
            _alvosDoGuia.Clear();
            Vector3 camera = CameraDaTela.Agora().Posicao;
            foreach (Blip marcador in World.GetAllBlips())
            {
                if (marcador == null || !marcador.Exists() || marcador.Alpha == 0 || ExibicaoDoMarcador.Escondido(marcador))
                    continue;
                if (CorDoMarcador(marcador.Color) == CorDoObjetivo.Nenhuma)
                    continue;

                Entity dono = marcador.Entity;
                if (dono != null && (!dono.Exists() || EhDoJogador(dono)))
                    continue;
                if (camera.DistanceTo(PosicaoDoAlvo(marcador)) <= AlcanceDoGuiaM)
                    _alvosDoGuia.Add(marcador);
            }
        }

        private static Vector3 PosicaoDoAlvo(Blip marcador)
        {
            Entity dono = marcador.Entity;
            return dono != null && dono.Exists() ? dono.Position : marcador.Position;
        }

        private void GuiarUmPasso()
        {
            CameraDaTela camera = CameraDaTela.Agora();
            AvisarTermica();

            if (!TentarAlvoMaisPertoDoCentro(camera, out Blip alvo, out float direita, out float acima, out bool naFrente))
                return;

            float centro = CentroDoGuia(camera, alvo);
            float doCentro = CameraDaTela.DistanciaDoCentro(direita, acima);
            bool noCentro = naFrente && doCentro <= (_alvoNoCentro == alvo.Handle ? centro * FolgaPraSairDoCentro : centro);

            // Já no centro ao abrir, o "Alvo no centro" abaixo diz tudo.
            if (!_ondeAlvoDito)
            {
                _ondeAlvoDito = true;
                if (!noCentro)
                    Fala.Pedir(OndeEstaOAlvo(camera, alvo, direita, acima, naFrente));
            }

            if (noCentro && _alvoNoCentro != alvo.Handle)
            {
                _alvoNoCentro = alvo.Handle;
                TocarTomDoCentro();
                Fala.Pedir(AlvoNoCentro(camera, alvo));
                return;
            }

            if (!noCentro)
                _alvoNoCentro = 0;
            TocarTomDoGuia(camera, direita, acima, naFrente, noCentro);
        }

        /// <summary>O alvo mais perto do centro da tela; se todos estão atrás da câmera, o mais perto do jogador.</summary>
        private bool TentarAlvoMaisPertoDoCentro(CameraDaTela camera, out Blip alvo, out float direita, out float acima, out bool naFrente)
        {
            alvo = null;
            direita = acima = 0f;
            naFrente = false;
            float melhor = float.MaxValue;

            foreach (Blip marcador in _alvosDoGuia)
            {
                if (!marcador.Exists())
                    continue;

                bool frente = camera.AnguloAte(PosicaoDoAlvo(marcador), out float d, out float a);
                // Atrás da câmera fica depois de qualquer um na frente.
                float nota = CameraDaTela.DistanciaDoCentro(d, a) + (frente ? 0f : 1000f);
                if (nota < melhor)
                {
                    melhor = nota;
                    alvo = marcador;
                    direita = d;
                    acima = a;
                    naFrente = frente;
                }
            }

            return alvo != null;
        }

        /// <summary>Quanto conta como centro pra esse alvo: o centro da tela mais o tamanho dele.</summary>
        private static float CentroDoGuia(CameraDaTela camera, Blip alvo)
        {
            float centro = Math.Max(CentroMinimoGraus, camera.MeioCampoVertical * FracaoDoCentroDoGuia);
            Entity dono = alvo.Entity;
            if (dono == null || !dono.Exists())
                return centro;

            float distancia = Math.Max(DistanciaDaCamera(camera, dono.Position), 0.1f);
            return centro + (float)(Math.Atan2(RaioDoModelo(dono), distancia) * 180.0 / Math.PI);
        }

        /// <summary>"Alvo vermelho à esquerda, abaixo." ou "Alvo amarelo atrás da câmera."</summary>
        private static string OndeEstaOAlvo(CameraDaTela camera, Blip alvo, float direita, float acima, bool naFrente)
        {
            string marca = NomeDaMarcaDeAlvo(CorDoMarcador(alvo.Color));
            if (!naFrente)
                return Texto.De("{0} atrás da câmera.", marca);

            // Fora da tela, a fração passa de 1 e a fala é "à esquerda", como deve.
            string onde = OndeNaTela(camera, direita, acima) ?? Texto.De("no centro");
            return Texto.De("{0} {1}.", marca, onde);
        }

        /// <summary>"Alvo no centro: Homem, parado, 80 metros." e, se tem parede no caminho, "atrás de algo".</summary>
        private string AlvoNoCentro(CameraDaTela camera, Blip alvo)
        {
            Entity dono = alvo.Entity;
            string quem;
            bool escondido = false;
            if (dono != null && dono.Exists())
            {
                float distancia = DistanciaDaCamera(camera, dono.Position);
                quem = DescreverNaVista(dono) + ", " + TextoDeDistancia.MetrosOuQuilometros(distancia);
                camera.AnguloAte(dono.Position, out float d, out float a);
                escondido = TemParedeNoCaminho(camera, new CoisaNoQuadro { Coisa = dono, Distancia = distancia, GrausADireita = d, GrausAcima = a });
            }
            else
            {
                quem = NomeDoMarcador(alvo) + ", " + TextoDeDistancia.MetrosOuQuilometros(DistanciaDaCamera(camera, alvo.Position));
            }

            return escondido
                ? Texto.De("Alvo no centro, atrás de algo: {0}.", quem)
                : Texto.De("Alvo no centro: {0}.", quem);
        }

        private void AvisarTermica()
        {
            if (_termicaDita || !Function.Call<bool>(Hash.GET_USINGSEETHROUGH))
                return;

            _termicaDita = true;
            Fala.Pedir(Texto.De("Visão térmica."));
        }

        /// <summary>
        /// Um bipe curto: no fone, o lado do alvo; a nota sobe se ele está acima do
        /// centro e desce se está abaixo. Atrás da câmera, um zumbido grave.
        /// </summary>
        private void TocarTomDoGuia(CameraDaTela camera, float direita, float acima, bool naFrente, bool noCentro)
        {
            if (!Vista.TonsDeGuia || noCentro)
                return;

            if (!naFrente)
            {
                Tons.Tocar(new Tom { Frequencia = NotaMinimaHz, Duracao = DuracaoDoTomS, Volume = Vista.VolumeDosTons, Onda = FormaDeOnda.DenteDeSerra });
                return;
            }

            float lado = Numeros.Limitar(direita / camera.MeioCampoHorizontal, -1f, 1f);
            float altura = Numeros.Limitar(acima / camera.MeioCampoVertical, -1f, 1f);
            Tons.Tocar(new Tom
            {
                Frequencia = Numeros.Limitar(NotaDoMeioHz * (float)Math.Pow(2.0, altura), NotaMinimaHz, NotaMaximaHz),
                Duracao = DuracaoDoTomS,
                Volume = Vista.VolumeDosTons,
                Lado = lado,
                Onda = FormaDeOnda.Triangulo,
            });
        }

        /// <summary>Dois bipes agudos no meio do fone: o alvo chegou no centro.</summary>
        private void TocarTomDoCentro()
        {
            if (!Vista.TonsDeGuia)
                return;

            var tom = new Tom { Frequencia = NotaDoCentroHz, Duracao = DuracaoDoTomDoCentroS, Volume = Vista.VolumeDosTons, Onda = FormaDeOnda.Seno };
            Tons.Tocar(tom);
            tom.Atraso = DuracaoDoTomDoCentroS * 1.5f;
            tom.Frequencia = NotaDoCentroHz * 1.5f;
            Tons.Tocar(tom);
        }

        /// <summary>Segurar Ctrl+NumPad 8: liga e desliga os tons de guia.</summary>
        private void AlternarTonsDaVista()
        {
            Vista.TonsDeGuia = !Vista.TonsDeGuia;
            _config.Salvar();
            Fala.Pedir(Vista.TonsDeGuia ? Texto.De("Tons de guia ligados.") : Texto.De("Tons de guia desligados."));
        }
    }
}

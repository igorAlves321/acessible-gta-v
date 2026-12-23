using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;

namespace Simulador
{
    /// <summary>Uma área do mapa falso: rua, cruzamento e bairro de quem está dentro.</summary>
    public sealed class Regiao
    {
        public Vector3 Centro;
        public float Raio;
        public string Rua;
        public string Cruzamento;
        public string CodigoDoBairro;
        public string Bairro;
    }

    /// <summary>
    /// O GTA de mentira. Chão plano, sem paredes: as pessoas e os carros andam em
    /// linha reta. Guarda o que o mod lê (posições, marcadores, legenda, controles)
    /// e anda um frame por vez com Passo().
    /// </summary>
    public sealed class Mundo
    {
        public static Mundo Atual;

        public readonly Dictionary<int, Coisa> Coisas = new Dictionary<int, Coisa>();
        public readonly List<Blip> Marcadores = new List<Blip>();
        public readonly List<Regiao> Regioes = new List<Regiao>();
        public readonly Dictionary<string, string> Rotulos = new Dictionary<string, string>();
        public readonly Dictionary<int, object> Globais = new Dictionary<int, object>();
        public readonly HashSet<int> ScriptsRodando = new HashSet<int>();
        private int _proximoHandle = 100;

        public Player Jogador;
        public Coisa Eu;

        // Tela
        public string Legenda = "";
        public string Ajuda = "";
        public bool AjudaNaTela;
        public bool LegendaNaTela;

        // Estado do jogo
        public bool MissaoAtiva;
        public bool MusicaDeConclusao;
        public bool Cena;
        /// <summary>O nome interno da cena tocando (como "pro_mcs_1"), ou nulo se a etapa não diz.</summary>
        public string NomeDaCena;
        public int CenaComecouEm;
        /// <summary>A velocidade do tempo que o mod pediu. Aqui só as cenas obedecem a ela.</summary>
        public float EscalaDoTempo = 1f;
        private float _tempoDaCena;
        /// <summary>Relógio das cenas: anda na velocidade do tempo do jogo.</summary>
        public int TempoDaCena => (int)_tempoDaCena;
        public readonly VigiaDaVelocidade Velocidade = new VigiaDaVelocidade();
        public bool JogoNoControle;
        public int Procurado;
        public bool EmCobertura;
        public Vector3? Waypoint;
        public float CameraRelativa;
        public float CameraInclinacao;
        public bool Algemado;

        // Controles: o que o jogador simulado aperta e o que o mod manda no próximo frame.
        public readonly HashSet<Control> Apertados = new HashSet<Control>();
        private readonly HashSet<Control> _apertadosAntes = new HashSet<Control>();
        public readonly Dictionary<Control, float> ValoresDoMod = new Dictionary<Control, float>();
        private readonly Dictionary<Control, float> _valoresDoModAgora = new Dictionary<Control, float>();
        public readonly HashSet<Control> Desligados = new HashSet<Control>();

        /// <summary>Os tiros do jogador: o relato conta acertos.</summary>
        public int Tiros, Acertos;
        private int _proximoTiro;
        private float _danoAcumulado;

        /// <summary>A ajuda "Jogador invencível" do mod liga isto (SET_PLAYER_INVINCIBLE / IsInvincible).</summary>
        public bool Invencivel;
        private int _entrandoAte = -1;
        private Coisa _entrandoEm;

        /// <summary>Eventos pro relato: entrou no carro, acertou, morreu.</summary>
        public event Action<string> AoAcontecer;

        public void Contar(string fato) => AoAcontecer?.Invoke(fato);

        public Mundo()
        {
            Atual = this;
            Jogador = new Player(__Marca.Valor);
            Jogador.__Bag["Handle"] = 0;
        }

        // ---------- Criar e achar ----------

        public Coisa CriarPessoa(PedHash modelo, Vector3 posicao, float rumo, string rotulo, Lado lado = Lado.Neutro)
        {
            var c = Criar(TipoDeCoisa.Pessoa, new Model(modelo), posicao, rumo, rotulo);
            c.Lado = lado;
            return c;
        }

        public Coisa CriarVeiculo(VehicleHash modelo, Vector3 posicao, float rumo, string rotulo)
        {
            var c = Criar(TipoDeCoisa.Veiculo, new Model(modelo), posicao, rumo, rotulo);
            c.Vida = 1000;
            c.VidaMaxima = 1000;
            return c;
        }

        public Coisa CriarObjeto(string modelo, Vector3 posicao, string rotulo) =>
            Criar(TipoDeCoisa.Objeto, new Model(modelo), posicao, 0, rotulo);

        private Coisa Criar(TipoDeCoisa tipo, Model modelo, Vector3 posicao, float rumo, string rotulo)
        {
            var c = new Coisa { Handle = _proximoHandle++, Tipo = tipo, Modelo = modelo, Posicao = posicao, Rumo = rumo, Rotulo = rotulo };
            c.Objeto = tipo == TipoDeCoisa.Pessoa ? new Ped(__Marca.Valor) : tipo == TipoDeCoisa.Veiculo ? (Entity)new Vehicle(__Marca.Valor) : new Prop(__Marca.Valor);
            c.Objeto.__Bag["__coisa"] = c;
            c.Objeto.__Bag["Handle"] = c.Handle;
            Coisas[c.Handle] = c;
            return c;
        }

        /// <summary>Some do mundo (como o jogo apaga o que a missão criou).</summary>
        public void Apagar(Coisa c)
        {
            if (c == null) return;
            c.Existe = false;
            if (c.Veiculo != null) Sair(c);
            foreach (Coisa o in c.Ocupantes.ToList()) Sair(o);
            Coisas.Remove(c.Handle);
            foreach (Blip b in Marcadores.Where(b => DonoDe(b) == c).ToList()) RemoverMarcador(b);
        }

        public Coisa De(object o) => o is __IStub s && s.__Bag.TryGetValue("__coisa", out object c) ? (Coisa)c : null;

        public Coisa PeloHandle(int handle) => Coisas.TryGetValue(handle, out Coisa c) ? c : null;

        public IEnumerable<Coisa> Pessoas => Coisas.Values.Where(c => c.Tipo == TipoDeCoisa.Pessoa && c.Existe);
        public IEnumerable<Coisa> Veiculos => Coisas.Values.Where(c => c.Tipo == TipoDeCoisa.Veiculo && c.Existe);

        // ---------- Marcadores ----------

        public Blip Marcar(Coisa dono, BlipColor cor, BlipSprite icone = BlipSprite.Standard, string nome = null)
        {
            var b = NovoMarcador(cor, icone, nome);
            b.__Bag["__dono"] = dono;
            return b;
        }

        public Blip Marcar(Vector3 ponto, BlipColor cor, BlipSprite icone = BlipSprite.Standard, string nome = null)
        {
            var b = NovoMarcador(cor, icone, nome);
            b.__Bag["__ponto"] = ponto;
            return b;
        }

        private Blip NovoMarcador(BlipColor cor, BlipSprite icone, string nome)
        {
            var b = new Blip(__Marca.Valor);
            b.__Bag["Handle"] = _proximoHandle++;
            b.__Bag["Color"] = cor;
            b.__Bag["Sprite"] = icone;
            b.__Bag["Alpha"] = 255;
            b.__Bag["__nome"] = nome;
            b.__Bag["__existe"] = true;
            Marcadores.Add(b);
            return b;
        }

        public void RemoverMarcador(Blip b)
        {
            if (b == null) return;
            b.__Bag["__existe"] = false;
            Marcadores.Remove(b);
        }

        public void LimparMarcadores()
        {
            foreach (Blip b in Marcadores.ToList()) RemoverMarcador(b);
        }

        public Coisa DonoDe(Blip b) => b.__Bag.TryGetValue("__dono", out object d) ? (Coisa)d : null;

        public Vector3 PosicaoDe(Blip b) =>
            DonoDe(b) is Coisa c ? c.Onde : b.__Bag.TryGetValue("__ponto", out object p) ? (Vector3)p : Vector3.Zero;

        // ---------- Veículos ----------

        /// <summary>O último veículo do jogador, mesmo depois de descer.</summary>
        public Coisa UltimoVeiculo;

        public void Entrar(Coisa pessoa, Coisa veiculo, int assento = -1)
        {
            if (pessoa.Veiculo != null) Sair(pessoa);
            Coisa ocupado = veiculo.Ocupantes.FirstOrDefault(o => o.Assento == assento);
            if (ocupado != null) Sair(ocupado);
            pessoa.Veiculo = veiculo;
            if (pessoa == Eu) UltimoVeiculo = veiculo;
            pessoa.Assento = assento;
            pessoa.Tarefa = null;
            veiculo.Ocupantes.Add(pessoa);
        }

        public void Sair(Coisa pessoa)
        {
            Coisa v = pessoa.Veiculo;
            if (v == null) return;
            v.Ocupantes.Remove(pessoa);
            pessoa.Veiculo = null;
            pessoa.Assento = -1;
            pessoa.Posicao = v.Posicao - v.Direita * 1.5f;
            pessoa.Velocidade = Vector3.Zero;
        }

        // ---------- Lugar ----------

        public Regiao RegiaoEm(Vector3 p) =>
            Regioes.Where(r => r.Centro.DistanceTo2D(p) <= r.Raio).OrderBy(r => r.Raio).FirstOrDefault();

        /// <summary>
        /// Altura do chão. Cada região é um platô na altura do seu centro, e perto da borda
        /// o chão desce ou sobe aos poucos (100 m) até a região de fora, sem degrau.
        /// </summary>
        public float AlturaDoChao(Vector3 p)
        {
            const float Rampa = 100f;
            var dentro = Regioes.Where(r => r.Centro.DistanceTo2D(p) <= r.Raio).OrderBy(r => r.Raio).ToList();
            if (dentro.Count == 0)
                return Regioes.Count == 0 ? 0f : Regioes.OrderBy(r => r.Centro.DistanceTo2D(p) - r.Raio).First().Centro.Z;
            float z = dentro[dentro.Count - 1].Centro.Z;
            for (int i = dentro.Count - 2; i >= 0; i--)
            {
                Regiao r = dentro[i];
                float t = Math.Clamp((r.Centro.DistanceTo2D(p) - (r.Raio - Rampa)) / Rampa, 0f, 1f);
                z = r.Centro.Z + (z - r.Centro.Z) * t;
            }
            return z;
        }

        private void ColarNoChao()
        {
            foreach (Coisa c in Coisas.Values)
            {
                if (!c.Existe || (c.Tipo == TipoDeCoisa.Pessoa && c.Veiculo != null)) continue;
                c.Posicao.Z = AlturaDoChao(c.Posicao) + (c.Tipo == TipoDeCoisa.Pessoa ? 1f : 0.5f);
            }
        }

        // ---------- Controles ----------

        public bool Apertado(Control c) => Apertados.Contains(c) || (_valoresDoModAgora.TryGetValue(c, out float v) && v > 0.5f);

        public bool AcabouDeApertar(Control c) => Apertados.Contains(c) && !_apertadosAntes.Contains(c);

        /// <summary>De -1 a 1 (alavancas) ou de 0 a 1 (gatilhos), como o jogo dá.</summary>
        public float Valor(Control c)
        {
            if (_valoresDoModAgora.TryGetValue(c, out float doMod)) return doMod;
            switch (c)
            {
                case Control.MoveLeftRight: return (Apertados.Contains(Control.MoveRightOnly) ? 1 : 0) - (Apertados.Contains(Control.MoveLeftOnly) ? 1 : 0);
                case Control.MoveUpDown: return (Apertados.Contains(Control.MoveDownOnly) ? 1 : 0) - (Apertados.Contains(Control.MoveUpOnly) ? 1 : 0);
                case Control.VehicleMoveLeftRight: return (Apertados.Contains(Control.VehicleMoveRightOnly) ? 1 : 0) - (Apertados.Contains(Control.VehicleMoveLeftOnly) ? 1 : 0);
                default: return Apertados.Contains(c) ? 1 : 0;
            }
        }

        // ---------- Um frame ----------

        public void Passo()
        {
            float dt = Tempo.Frame / 1000f;
            _valoresDoModAgora.Clear();
            foreach (var kv in ValoresDoMod) _valoresDoModAgora[kv.Key] = kv.Value;
            ValoresDoMod.Clear();

            if (!Cena && !JogoNoControle && !Eu.Morta)
                ControlarJogador(dt);

            foreach (Coisa c in Coisas.Values.ToList())
            {
                if (!c.Existe || c.Morta) { if (c.Tipo == TipoDeCoisa.Pessoa && c.Veiculo == null) c.Velocidade = Vector3.Zero; continue; }
                if (c.Tipo == TipoDeCoisa.Pessoa && c.Tarefa != null)
                    FazerTarefa(c, dt);
            }

            foreach (Coisa v in Veiculos.ToList())
            {
                v.Posicao += v.Velocidade * dt;
                if (v.Motorista == null || v.Motorista.Tarefa == null && v.Motorista != Eu)
                    v.Velocidade *= 0.97f; // sem ninguém dirigindo, para
            }

            Combate(dt);
        }

        /// <summary>Depois de tudo no frame: guarda o que estava apertado, pra saber o "acabou de apertar" no próximo.</summary>
        public void FimDoFrame()
        {
            Velocidade.Olhar(this);
            _tempoDaCena += Tempo.Frame * EscalaDoTempo;
            ColarNoChao();
            _apertadosAntes.Clear();
            foreach (Control c in Apertados) _apertadosAntes.Add(c);
            Desligados.Clear();
        }

        private void ControlarJogador(float dt)
        {
            if (Apertado(Control.MoveUpOnly) || Eu.Tarefa != null) EmCobertura = false;

            // Entrar e sair do veículo com F.
            if (_entrandoEm != null && Tempo.Agora >= _entrandoAte)
            {
                Entrar(Eu, _entrandoEm, -1);
                Contar("entrou no veículo: " + _entrandoEm);
                _entrandoEm = null;
            }

            if (AcabouDeApertar(Control.Enter) && !Desligados.Contains(Control.Enter))
            {
                if (Eu.Veiculo != null)
                {
                    Contar("saiu do veículo: " + Eu.Veiculo);
                    Sair(Eu);
                }
                else
                {
                    Coisa perto = Veiculos.Where(v => !v.Morta && v.Posicao.DistanceTo2D(Eu.Posicao) < 4f)
                        .OrderBy(v => v.Posicao.DistanceTo2D(Eu.Posicao)).FirstOrDefault();
                    if (perto != null)
                    {
                        _entrandoEm = perto;
                        _entrandoAte = Tempo.Agora + 1500;
                        Eu.Tarefa = null;
                    }
                    else
                    {
                        Contar("apertou F sem veículo a menos de 4 m");
                    }
                }
            }

            // Mouse pros lados: gira a câmera.
            // (o rumo do GTA cresce pra esquerda, então mouse pra direita diminui)
            CameraRelativa = Normal(CameraRelativa - (Valor(Control.LookLeftRight) + (Apertados.Contains(Control.LookRightOnly) ? 1 : 0) - (Apertados.Contains(Control.LookLeftOnly) ? 1 : 0)) * 120f * dt + 180f) - 180f;

            // Como no jogo: chegar perto do waypoint apaga ele.
            if (Waypoint != null && Eu.Onde.DistanceTo2D(Waypoint.Value) < (Eu.Veiculo != null ? 15f : 5f))
            {
                Waypoint = null;
                Contar("o jogador chegou ao waypoint, e o jogo apagou ele.");
            }

            if (Eu.Tarefa != null)
            {
                CameraRelativa *= 0.97f; // andando sozinho, a câmera volta pra trás do personagem
                return; // o piloto do mod está no controle
            }

            if (Eu.Veiculo != null && Eu.Assento == -1)
                DirigirPeloControle(Eu.Veiculo, dt);
            else if (Eu.Veiculo == null && _entrandoEm == null)
                AndarPeloControle(dt);
        }

        private void AndarPeloControle(float dt)
        {
            float frente = -Valor(Control.MoveUpDown);
            float lado = Valor(Control.MoveLeftRight);
            if (Math.Abs(frente) < 0.1f && Math.Abs(lado) < 0.1f)
            {
                Eu.Velocidade = Vector3.Zero;
                if (Apertado(Control.Aim)) VirarOCorpo(RumoDaCamera); // mirando, o corpo vira pra câmera
                return;
            }

            float rumoDaCamera = RumoDaCamera;
            var camera = new Coisa { Rumo = rumoDaCamera };
            Vector3 direcao = Vector3.Normalize(camera.Frente * frente + camera.Direita * lado);
            float velocidade = Apertado(Control.Sprint) ? 7f : 5f;
            Eu.Velocidade = direcao * velocidade;
            Eu.Posicao += Eu.Velocidade * dt;
            VirarOCorpo(direcao.ToHeading()); // o corpo vira pra onde anda; a câmera fica onde estava
        }

        /// <summary>Vira o personagem sem mexer pra onde a câmera olha.</summary>
        private void VirarOCorpo(float rumo)
        {
            float camera = RumoDaCamera;
            Eu.Rumo = Normal(rumo);
            CameraRelativa = Normal(camera - Eu.Rumo + 180f) - 180f;
        }

        private void DirigirPeloControle(Coisa v, float dt)
        {
            float acelera = Valor(Control.VehicleAccelerate);
            float freia = Valor(Control.VehicleBrake);
            float vira = Valor(Control.VehicleMoveLeftRight);
            float vel = Vector3.Dot(v.Velocidade, v.Frente);
            vel += acelera * 9f * dt;
            vel -= freia * (vel > 0 ? 15f : 5f) * dt;
            vel *= 0.995f;
            vel = Math.Max(-10f, Math.Min(45f, vel));
            v.Rumo = Normal(v.Rumo - vira * 70f * dt * Math.Min(1f, Math.Abs(vel) / 6f) * Math.Sign(vel == 0 ? 1 : vel));
            v.Velocidade = v.Frente * vel;
            CameraRelativa *= 0.9f;
        }

        public float RumoDaCamera => Normal((Eu.Veiculo?.Rumo ?? Eu.Rumo) + CameraRelativa);

        public Vector3 DirecaoDaCamera
        {
            get
            {
                var c = new Coisa { Rumo = RumoDaCamera };
                double p = CameraInclinacao * Math.PI / 180;
                return Vector3.Normalize(c.Frente * (float)Math.Cos(p) + new Vector3(0, 0, (float)Math.Sin(p)));
            }
        }

        public static float Normal(float rumo)
        {
            rumo %= 360f;
            return rumo < 0 ? rumo + 360f : rumo;
        }

        // ---------- Tarefas ----------

        private void FazerTarefa(Coisa c, float dt)
        {
            switch (c.Tarefa)
            {
                case IrAPe ir:
                    if (c.Veiculo != null) { Sair(c); }
                    if (AndarAte(c, ir.Alvo, ir.Velocidade, ir.Chegada, dt)) { c.Tarefa = null; c.Velocidade = Vector3.Zero; }
                    break;

                case EntrarNoVeiculo ent:
                    if (ent.Veiculo.Morta || !ent.Veiculo.Existe) { c.Tarefa = null; break; }
                    if (AndarAte(c, ent.Veiculo.Posicao, 5f, 2.5f, dt)) Entrar(c, ent.Veiculo, ent.Assento);
                    break;

                case Dirigir d:
                    if (c.Veiculo == null || c.Assento != -1) { c.Tarefa = null; break; }
                    if (d.Alvo == null) Vagar(c.Veiculo, d.Velocidade, dt);
                    else if (DirigirAte(c.Veiculo, d.Alvo.Value, d.Velocidade, d.Chegada, dt)) { c.Tarefa = null; c.Veiculo.Velocidade = Vector3.Zero; }
                    break;

                case Perseguir p:
                    if (c.Veiculo == null || p.Alvo == null || !p.Alvo.Existe) { c.Tarefa = null; break; }
                    Vector3 atras = p.Alvo.Onde - p.Alvo.Frente * p.Distancia;
                    float velAlvo = p.Alvo.Veiculo?.Velocidade2D ?? p.Alvo.Velocidade2D;
                    float distancia = c.Veiculo.Posicao.DistanceTo2D(atras);
                    float vel = Math.Min(p.Velocidade, velAlvo + distancia * 0.5f);
                    DirigirAte(c.Veiculo, atras, Math.Max(vel, 3f), 1f, dt);
                    break;

                case Rota r:
                    if (r.Indice >= r.Pontos.Count) { c.Tarefa = null; if (c.Veiculo != null) c.Veiculo.Velocidade = Vector3.Zero; break; }
                    float velRota = r.Velocidade;
                    if (r.EsperaPeloJogador > 0 && c.Onde.DistanceTo2D(Eu.Onde) > r.EsperaPeloJogador)
                        velRota = 2f; // o elástico: espera quem ficou pra trás
                    bool chegou = c.Veiculo != null
                        ? DirigirAte(c.Veiculo, r.Pontos[r.Indice], velRota, 8f, dt)
                        : AndarAte(c, r.Pontos[r.Indice], velRota, 1.5f, dt);
                    if (chegou) r.Indice++;
                    break;

                case Atacar a:
                    c.Velocidade = Vector3.Zero;
                    if (a.Alvo != null) c.Rumo = (a.Alvo.Onde - c.Onde).ToHeading();
                    break;
            }
        }

        private static bool AndarAte(Coisa c, Vector3 alvo, float velocidade, float chegada, float dt)
        {
            Vector3 falta = alvo - c.Posicao;
            falta.Z = 0;
            float d = falta.Length();
            if (d <= chegada) return true;
            Vector3 dir = falta / d;
            float passo = Math.Min(d, velocidade * dt);
            c.Posicao += dir * passo;
            c.Posicao.Z = alvo.Z == 0 ? c.Posicao.Z : c.Posicao.Z + (alvo.Z - c.Posicao.Z) * Math.Min(1f, passo / d);
            c.Velocidade = dir * velocidade;
            c.Rumo = dir.ToHeading();
            return false;
        }

        private static bool DirigirAte(Coisa v, Vector3 alvo, float velocidade, float chegada, float dt)
        {
            Vector3 falta = alvo - v.Posicao;
            falta.Z = 0;
            float d = falta.Length();
            if (d <= chegada) return true;

            // Vira na direção do alvo e reduz pra chegar sem passar.
            float rumoAlvo = falta.ToHeading();
            float diferenca = Normal(rumoAlvo - v.Rumo + 180f) - 180f;
            v.Rumo = Normal(v.Rumo + Math.Max(-90f * dt, Math.Min(90f * dt, diferenca)));
            float vel = Math.Min(velocidade, Math.Max(4f, d / 1.5f));
            if (Math.Abs(diferenca) > 60f) vel = Math.Min(vel, 6f);
            v.Velocidade = v.Frente * vel;
            v.Posicao.Z += (alvo.Z - v.Posicao.Z) * Math.Min(1f, vel * dt / Math.Max(d, 0.1f));
            return false;
        }

        private void Vagar(Coisa v, float velocidade, float dt)
        {
            // Sem ruas no mundo falso: segue em frente e vira um pouco de vez em quando.
            if (Tempo.Agora % 8000 < Tempo.Frame) v.Rumo = Normal(v.Rumo + 30f);
            v.Velocidade = v.Frente * Math.Min(velocidade, 25f);
        }

        // ---------- Combate ----------

        private void Combate(float dt)
        {
            // Inimigos atiram no jogador.
            foreach (Coisa inimigo in Pessoas.Where(p => p.Lado == Lado.Inimigo || p.Lado == Lado.Policia && Procurado > 0).ToList())
            {
                if (inimigo.Morta || inimigo.DanoPorSegundo <= 0) continue;
                float d = inimigo.Onde.DistanceTo(Eu.Onde);
                if (d > 60f || Eu.Morta) continue;
                inimigo.Atirando = true;
                _danoAcumulado += inimigo.DanoPorSegundo * dt * (Eu.Veiculo != null ? 0.3f : 1f) * (Invencivel ? 0f : 1f);
            }

            while (_danoAcumulado >= 1f)
            {
                _danoAcumulado -= 1f;
                if (Eu.Colete > 0) Eu.Colete--; else Eu.Vida--;
            }

            if (Eu.Vida <= 0 && !Eu.Morta) Eu.Vida = 0;

            // O jogador atira: acerta quem está no meio da mira.
            bool armado = Eu.Arma != (uint)WeaponHash.Unarmed;
            // Numa tarefa, o gatilho do jogador não faz nada: quem atira é a tarefa.
            var indo = Eu.Tarefa as IrAPe;
            bool atira = Eu.Tarefa == null ? Apertado(Control.Attack) && !Desligados.Contains(Control.Attack) : indo != null && indo.Atira;
            if (!armado || !atira || Tempo.Agora < _proximoTiro || Eu.Morta || Cena)
                return;

            _proximoTiro = Tempo.Agora + 300;
            Tiros++;
            Coisa acertado = indo?.MiraEm ?? NaMira(3.5f);
            if (acertado == null)
            {
                Contar("tiro sem acertar ninguém");
                return;
            }

            Acertos++;
            acertado.Vida -= 45;
            if (acertado.Lado == Lado.Neutro) acertado.Lado = Lado.Inimigo; // atirar em neutro vira briga
            if (acertado.Morta) Contar("matou: " + acertado);
        }

        /// <summary>Quem está no meio da mira (até o ângulo dado), o mais perto primeiro.</summary>
        public Coisa NaMira(float angulo)
        {
            Vector3 olho = Eu.Onde + new Vector3(0, 0, 0.6f);
            Vector3 dir = DirecaoDaCamera;
            return Pessoas.Where(p => p != Eu && !p.Morta && p.Visivel)
                .Select(p => (p, para: p.Onde + new Vector3(0, 0, 0.5f) - olho))
                .Where(x => x.para.Length() < 90f && Vector3.Angle(dir, x.para) <= angulo)
                .OrderBy(x => x.para.Length()).Select(x => x.p).FirstOrDefault();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Recurso de listas do que tem por perto: veículos, portas e portões,
    /// pessoas e objetos, do mais perto pro mais longe, com distância e direção.
    /// A varredura só roda quando a tecla é apertada, nunca no tick.
    /// </summary>
    public partial class ModPrincipal
    {
        /// <summary>Um item achado numa varredura, pronto pra virar fala.</summary>
        private struct ItemProximo
        {
            public string Descricao;
            public float DistanciaNoChao;
            public float DiferencaDeAltura;
            public string Direcao;
        }

        // Segurar a tecla gera repetição do Windows; sem isso a lista
        // recomeçaria a cada repetição e nunca terminaria de ser lida.
        private const int IntervaloMinimoEntreListasMs = 400;
        private string _ultimaLista;
        private DateTime _horaDaUltimaLista = DateTime.MinValue;

        private void ListarVeiculosProximos()
        {
            Vehicle veiculoDoJogador = Veiculos.AtualDe(Game.Player.Character);

            ListarProximos(Acoes.ListarVeiculos, Texto.De("Veículos"), Texto.De("Nenhum veículo por perto."),
                (jogador, raio) => World.GetNearbyVehicles(jogador.Position, raio),
                veiculo =>
                {
                    if (veiculo.IsDead || (veiculoDoJogador != null && veiculo == veiculoDoJogador))
                        return null;

                    string nome = Veiculos.Nome(veiculo);
                    return _config.DetalharListasDeProximidade ? nome + SituacaoDoVeiculo(veiculo) : nome;
                });
        }

        private void ListarPortasProximas()
        {
            ListarProximos(Acoes.ListarPortas, Texto.De("Portas"), Texto.De("Nenhuma porta por perto."),
                (jogador, raio) => World.GetNearbyProps(jogador.Position, raio),
                objeto =>
                {
                    if (NaMaoDoJogador(objeto) || !PortaNoSistemaDoJogo(objeto, out int idDaPorta))
                        return null;

                    string nome = Texto.De("Porta ou portão");
                    return _config.DetalharListasDeProximidade ? nome + ", " + EstadoDaPorta(idDaPorta) : nome;
                });
        }

        private void ListarPessoasProximas()
        {
            ListarProximos(Acoes.ListarPessoas, Texto.De("Pessoas"), Texto.De("Ninguém por perto."),
                (jogador, raio) => World.GetNearbyPeds(jogador, raio),
                pessoa =>
                {
                    if (pessoa.IsDead || pessoa == Game.Player.Character)
                        return null;

                    string quem = QuemEPessoa(pessoa);
                    return _config.DetalharListasDeProximidade ? quem + ", " + DetalheDaPessoa(pessoa) : quem;
                });
        }

        private void ListarObjetosProximos()
        {
            ListarProximos(Acoes.ListarObjetos, Texto.De("Objetos"), Texto.De("Nenhum objeto por perto."),
                (jogador, raio) => World.GetNearbyProps(jogador.Position, raio),
                objeto =>
                {
                    // Portas e portões ficam na lista de portas.
                    bool ignorar = NaMaoDoJogador(objeto) || PortaNoSistemaDoJogo(objeto, out _);
                    return ignorar ? null : TamanhoDoObjeto(objeto);
                });
        }

        /// <summary>
        /// O caminho de toda lista: varre, descreve cada coisa visível e fala.
        /// Uma lista nova só precisa dizer o que buscar e como descrever.
        /// </summary>
        /// <param name="buscar">Recebe o jogador e o raio em metros.</param>
        /// <param name="descrever">Texto do item, ou null pra deixar ele fora da lista.</param>
        private void ListarProximos<T>(string acao, string titulo, string textoVazio,
            Func<Ped, float, T[]> buscar, Func<T, string> descrever) where T : Entity
        {
            if (ListaRepetida(acao))
                return;

            Ped jogador = Game.Player.Character;
            var itens = new List<ItemProximo>();

            foreach (T coisa in buscar(jogador, RaioDasListas()))
            {
                try
                {
                    if (coisa == null || !coisa.Exists() || !coisa.IsVisible)
                        continue;

                    string descricao = descrever(coisa);
                    if (descricao != null)
                        itens.Add(MontarItem(jogador.Position, coisa.Position, descricao));
                }
                catch (Exception ex)
                {
                    // Uma coisa que some no meio da varredura não pode derrubar a lista toda.
                    Log.Erro("Item ignorado na lista " + titulo + ".", ex);
                }
            }

            FalarLista(titulo, textoVazio, itens);
        }

        // ------------------------------------------------------------------
        // Montagem e fala da lista
        // ------------------------------------------------------------------

        private bool ListaRepetida(string acao)
        {
            DateTime agora = DateTime.UtcNow;
            bool repetida = acao == _ultimaLista
                && (agora - _horaDaUltimaLista).TotalMilliseconds < IntervaloMinimoEntreListasMs;

            _ultimaLista = acao;
            _horaDaUltimaLista = agora;
            return repetida;
        }

        private float RaioDasListas()
        {
            float raio = _config.RaioDasListasDeProximidade;
            return raio < 1f ? 25f : raio;
        }

        private static ItemProximo MontarItem(Vector3 origem, Vector3 alvo, string descricao)
        {
            return new ItemProximo
            {
                Descricao = descricao,
                DistanciaNoChao = Geometria.Distancia2D(origem, alvo),
                DiferencaDeAltura = alvo.Z - origem.Z,
                Direcao = Bussola.Direcao(alvo - origem),
            };
        }

        private void FalarLista(string titulo, string textoVazio, List<ItemProximo> itens)
        {
            if (itens.Count == 0)
            {
                Fala.Pedir(textoVazio);
                return;
            }

            itens.Sort((a, b) => a.DistanciaNoChao.CompareTo(b.DistanciaNoChao));

            int limite = _config.LimiteDeItensNasListas;
            if (limite < 1)
                limite = 10;
            int lidos = Math.Min(limite, itens.Count);

            var texto = new StringBuilder(titulo).Append(": ");
            for (int i = 0; i < lidos; i++)
            {
                ItemProximo item = itens[i];
                texto.Append(item.Descricao)
                     .Append(", ")
                     .Append(TextoDeDistancia.Metros(item.DistanciaNoChao))
                     .Append(' ')
                     .Append(item.Direcao);

                // Menos de 2 metros de diferença é o mesmo andar; não vale a fala.
                if (Math.Abs(item.DiferencaDeAltura) >= 2f)
                {
                    string altura = TextoDeDistancia.Metros(Math.Abs(item.DiferencaDeAltura));
                    texto.Append(", ")
                         .Append(item.DiferencaDeAltura > 0 ? Texto.De("{0} acima", altura) : Texto.De("{0} abaixo", altura));
                }

                texto.Append(". ");
            }

            // O que não foi lido é contado em voz alta, nunca some calado.
            int restantes = itens.Count - lidos;
            if (restantes > 0)
                texto.Append(Texto.De("E mais {0}.", restantes));

            Fala.Pedir(texto.ToString().TrimEnd());
        }

        // ------------------------------------------------------------------
        // Veículos
        // ------------------------------------------------------------------

        private static string SituacaoDoVeiculo(Vehicle veiculo)
        {
            var texto = new StringBuilder();

            int kmPorHora = (int)Math.Round(veiculo.Speed * TextoDeVelocidade.KmhPorMetroPorSegundo);
            if (kmPorHora < 2)
            {
                texto.Append(", ").Append(Texto.De("parado"));
            }
            else
            {
                Vector3 frente = veiculo.ForwardVector;
                texto.Append(", ").Append(Texto.De("a {0} quilômetros por hora indo {1}", kmPorHora, Bussola.Direcao(frente)));
            }

            Ped motorista = veiculo.Driver;
            bool temMotorista = motorista != null && motorista.Exists() && motorista.IsAlive;
            int ocupantes = (temMotorista ? 1 : 0) + Veiculos.PassageirosVivos(veiculo);
            if (ocupantes == 0)
                texto.Append(", ").Append(Texto.De("vazio"));
            else
                texto.Append(", ").Append(ocupantes == 1 ? Texto.De("com 1 pessoa") : Texto.De("com {0} pessoas", ocupantes));

            if (veiculo.IsSirenActive)
                texto.Append(", ").Append(Texto.De("sirene ligada"));

            return texto.ToString();
        }

        // ------------------------------------------------------------------
        // Pessoas
        // ------------------------------------------------------------------

        private static string QuemEPessoa(Ped pessoa)
        {
            string seguranca = Segurancas.NomeDe(pessoa);
            if (seguranca != null)
                return seguranca;

            Model modelo = pessoa.Model;

            // Os três protagonistas têm modelo próprio.
            if (modelo == PedHash.Michael)
                return "Michael";
            if (modelo == PedHash.Franklin)
                return "Franklin";
            if (modelo == PedHash.Trevor)
                return "Trevor";

            if (modelo.IsAnimalPed)
                return Texto.De("Animal");

            // GET_PED_TYPE: 6 polícia, 20 paramédico, 21 bombeiro, 27 SWAT, 29 soldado.
            int tipo = Function.Call<int>(Hash.GET_PED_TYPE, pessoa);
            switch (tipo)
            {
                case 6:
                case 27: return Texto.De("Policial");
                case 20: return Texto.De("Paramédico");
                case 21: return Texto.De("Bombeiro");
                case 29: return Texto.De("Soldado");
            }

            if (modelo.IsFemalePed)
                return Texto.De("Mulher");
            if (modelo.IsMalePed)
                return Texto.De("Homem");
            return Texto.De("Pessoa");
        }

        /// <summary>A arma de fogo na mão, se houver, que importa mais, e depois o que a pessoa faz.</summary>
        private static string DetalheDaPessoa(Ped pessoa)
        {
            // O nome da lista é "Mulher" ou "Homem": o resto concorda com ele. Bicho e quem não tem gênero ficam no masculino.
            bool feminina = pessoa.Model.IsFemalePed && !pessoa.Model.IsAnimalPed;
            string faz = OQueAPessoaFaz(pessoa, feminina);
            if (!Pessoas.ArmadaPraAtirar(pessoa))
                return faz;

            string arma = Armas.NomeNoJogo(pessoa.Weapons.Current);
            string armada = arma == null
                ? (feminina ? Texto.De("armada") : Texto.De("armado"))
                : (feminina ? Texto.De("armada com {0}", arma) : Texto.De("armado com {0}", arma));
            return armada + ", " + faz;
        }

        /// <summary>O que a pessoa está fazendo, da situação mais urgente pra mais calma.</summary>
        private static string OQueAPessoaFaz(Ped pessoa, bool feminina)
        {
            if (pessoa.IsInjured)
                return feminina ? Texto.De("ferida") : Texto.De("ferido");

            if (pessoa.IsInVehicle())
            {
                Vehicle veiculo = pessoa.CurrentVehicle;
                string nome = veiculo != null ? Veiculos.Nome(veiculo) : Texto.De("veículo");
                bool dirige = veiculo != null && veiculo.Driver == pessoa;
                return dirige ? Texto.De("dirigindo {0}", nome) : Texto.De("dentro de {0}", nome);
            }

            if (pessoa.IsShooting)
                return Texto.De("atirando");
            if (pessoa.IsInMeleeCombat)
                return Texto.De("brigando");
            if (pessoa.IsInCombat)
                return Texto.De("em combate");
            if (pessoa.IsAiming)
                return Texto.De("mirando");
            if (pessoa.IsFleeing)
                return Texto.De("fugindo");
            if (pessoa.IsOnFire)
                return Texto.De("pegando fogo");
            if (pessoa.IsRagdoll)
                return feminina ? Texto.De("caída no chão") : Texto.De("caído no chão");
            if (pessoa.IsSwimming)
                return Texto.De("nadando");
            if (pessoa.IsFalling)
                return Texto.De("caindo");
            if (pessoa.IsClimbing)
                return Texto.De("subindo");
            if (pessoa.IsInCover)
                return feminina ? Texto.De("protegida") : Texto.De("protegido");

            Vector3 frente = pessoa.ForwardVector;
            if (pessoa.IsSprinting)
                return Texto.De("correndo rápido {0}", Bussola.Direcao(frente));
            if (pessoa.IsRunning)
                return Texto.De("correndo {0}", Bussola.Direcao(frente));
            if (pessoa.IsWalking)
                return Texto.De("andando {0}", Bussola.Direcao(frente));

            return feminina ? Texto.De("parada") : Texto.De("parado");
        }

        // ------------------------------------------------------------------
        // Portas e objetos
        // ------------------------------------------------------------------

        private static bool NaMaoDoJogador(Prop objeto) => objeto.IsAttachedTo(Game.Player.Character);

        /// <summary>
        /// Pergunta ao sistema de portas do jogo se o objeto é uma porta ou
        /// portão que ele controla. Só confia no id quando o native diz que achou.
        /// </summary>
        private static bool PortaNoSistemaDoJogo(Prop objeto, out int idDaPorta)
        {
            idDaPorta = 0;
            Vector3 posicao = objeto.Position;
            var saida = new OutputArgument();

            bool achou = Function.Call<bool>(Hash.DOOR_SYSTEM_FIND_EXISTING_DOOR,
                posicao.X, posicao.Y, posicao.Z, objeto.Model.Hash, saida);
            if (!achou)
                return false;

            idDaPorta = saida.GetResult<int>();
            return idDaPorta != 0;
        }

        /// <summary>
        /// Estados de porta do jogo (NativeDB, DOOR_SYSTEM_SET_DOOR_STATE): 0 livre,
        /// 1 trancada, 2 trancada até o jogador se afastar, 3 destrancada à força,
        /// 4 trancada à força, 5 aberta à força, 6 fechada à força. Só a tranca e o
        /// fechado à força seguram o jogador; o resto (e -1, porta que o jogo não
        /// conhece) fica pela abertura.
        /// </summary>
        private static bool PortaPresa(int estado) =>
            estado == 1 || estado == 2 || estado == 4 || estado == 6;

        private static string EstadoDaPorta(int idDaPorta)
        {
            int estado = Function.Call<int>(Hash.DOOR_SYSTEM_GET_DOOR_STATE, idDaPorta);
            if (PortaPresa(estado))
                return Texto.De("trancada");

            float abertura = Function.Call<float>(Hash.DOOR_SYSTEM_GET_OPEN_RATIO, idDaPorta);
            return Math.Abs(abertura) > 0.05f ? Texto.De("aberta") : Texto.De("fechada");
        }

        /// <summary>
        /// O jogo não dá nome de objeto. Por enquanto o objeto é descrito pelo
        /// tamanho da base, que já ajuda a saber se dá pra passar do lado.
        /// </summary>
        private static string TamanhoDoObjeto(Prop objeto)
        {
            (Vector3 minimo, Vector3 maximo) = objeto.Model.Dimensions;
            float largura = Math.Max(Math.Abs(maximo.X - minimo.X), Math.Abs(maximo.Y - minimo.Y));

            if (largura < 0.75f)
                return Texto.De("Objeto pequeno");
            int metros = (int)Math.Round(largura);
            return metros <= 1 ? Texto.De("Objeto de 1 metro") : Texto.De("Objeto de {0} metros", metros);
        }
    }
}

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

            ListarProximos(Acoes.ListarVeiculos, "Veículos", "Nenhum veículo por perto.",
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
            ListarProximos(Acoes.ListarPortas, "Portas", "Nenhuma porta por perto.",
                (jogador, raio) => World.GetNearbyProps(jogador.Position, raio),
                objeto =>
                {
                    if (NaMaoDoJogador(objeto) || !PortaNoSistemaDoJogo(objeto, out int idDaPorta))
                        return null;

                    const string nome = "Porta ou portão";
                    return _config.DetalharListasDeProximidade ? nome + ", " + EstadoDaPorta(idDaPorta) : nome;
                });
        }

        private void ListarPessoasProximas()
        {
            ListarProximos(Acoes.ListarPessoas, "Pessoas", "Ninguém por perto.",
                (jogador, raio) => World.GetNearbyPeds(jogador, raio),
                pessoa =>
                {
                    if (pessoa.IsDead || pessoa == Game.Player.Character)
                        return null;

                    string quem = QuemEPessoa(pessoa);
                    return _config.DetalharListasDeProximidade ? quem + ", " + OQueAPessoaFaz(pessoa) : quem;
                });
        }

        private void ListarObjetosProximos()
        {
            ListarProximos(Acoes.ListarObjetos, "Objetos", "Nenhum objeto por perto.",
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
                    texto.Append(", ")
                         .Append(TextoDeDistancia.Metros(Math.Abs(item.DiferencaDeAltura)))
                         .Append(item.DiferencaDeAltura > 0 ? " acima" : " abaixo");
                }

                texto.Append(". ");
            }

            // O que não foi lido é contado em voz alta, nunca some calado.
            int restantes = itens.Count - lidos;
            if (restantes > 0)
                texto.Append("E mais ").Append(restantes).Append('.');

            Fala.Pedir(texto.ToString().TrimEnd());
        }

        // ------------------------------------------------------------------
        // Veículos
        // ------------------------------------------------------------------

        private static string SituacaoDoVeiculo(Vehicle veiculo)
        {
            var texto = new StringBuilder();

            int kmPorHora = (int)Math.Round(veiculo.Speed * 3.6f);
            if (kmPorHora < 2)
            {
                texto.Append(", parado");
            }
            else
            {
                Vector3 frente = veiculo.ForwardVector;
                texto.Append(", a ").Append(kmPorHora).Append(" quilômetros por hora indo ")
                     .Append(Bussola.Direcao(frente));
            }

            Ped motorista = veiculo.Driver;
            bool temMotorista = motorista != null && motorista.Exists() && motorista.IsAlive;
            int ocupantes = (temMotorista ? 1 : 0) + veiculo.PassengerCount;
            if (ocupantes == 0)
                texto.Append(", vazio");
            else
                texto.Append(", com ").Append(ocupantes).Append(ocupantes == 1 ? " pessoa" : " pessoas");

            if (veiculo.IsSirenActive)
                texto.Append(", sirene ligada");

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
                return "Animal";

            // GET_PED_TYPE: 6 polícia, 20 paramédico, 21 bombeiro, 27 SWAT, 29 soldado.
            int tipo = Function.Call<int>(Hash.GET_PED_TYPE, pessoa);
            switch (tipo)
            {
                case 6:
                case 27: return "Policial";
                case 20: return "Paramédico";
                case 21: return "Bombeiro";
                case 29: return "Soldado";
            }

            if (modelo.IsFemalePed)
                return "Mulher";
            if (modelo.IsMalePed)
                return "Homem";
            return "Pessoa";
        }

        /// <summary>O que a pessoa está fazendo, da situação mais urgente pra mais calma.</summary>
        private static string OQueAPessoaFaz(Ped pessoa)
        {
            if (pessoa.IsInjured)
                return "ferida";

            if (pessoa.IsInVehicle())
            {
                Vehicle veiculo = pessoa.CurrentVehicle;
                string nome = veiculo != null ? Veiculos.Nome(veiculo) : "veículo";
                bool dirige = veiculo != null && veiculo.Driver == pessoa;
                return (dirige ? "dirigindo " : "dentro de ") + nome;
            }

            if (pessoa.IsShooting)
                return "atirando";
            if (pessoa.IsInMeleeCombat)
                return "brigando";
            if (pessoa.IsInCombat)
                return "em combate";
            if (pessoa.IsAiming)
                return "mirando";
            if (pessoa.IsFleeing)
                return "fugindo";
            if (pessoa.IsOnFire)
                return "pegando fogo";
            if (pessoa.IsRagdoll)
                return "caída no chão";
            if (pessoa.IsSwimming)
                return "nadando";
            if (pessoa.IsFalling)
                return "caindo";
            if (pessoa.IsClimbing)
                return "subindo";
            if (pessoa.IsInCover)
                return "protegida";

            Vector3 frente = pessoa.ForwardVector;
            if (pessoa.IsSprinting)
                return "correndo rápido " + Bussola.Direcao(frente);
            if (pessoa.IsRunning)
                return "correndo " + Bussola.Direcao(frente);
            if (pessoa.IsWalking)
                return "andando " + Bussola.Direcao(frente);

            return "parada";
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

        private static string EstadoDaPorta(int idDaPorta)
        {
            // Estado diferente de 0 é tranca ou porta presa por script:
            // nos dois casos o jogador não passa.
            int estado = Function.Call<int>(Hash.DOOR_SYSTEM_GET_DOOR_STATE, idDaPorta);
            if (estado != 0)
                return "trancada";

            float abertura = Function.Call<float>(Hash.DOOR_SYSTEM_GET_OPEN_RATIO, idDaPorta);
            return Math.Abs(abertura) > 0.05f ? "aberta" : "fechada";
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
                return "Objeto pequeno";
            int metros = (int)Math.Round(largura);
            return metros <= 1 ? "Objeto de 1 metro" : "Objeto de " + metros + " metros";
        }
    }
}

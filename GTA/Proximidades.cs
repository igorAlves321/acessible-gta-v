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
            if (ListaRepetida(Acoes.ListarVeiculos))
                return;

            Ped jogador = Game.Player.Character;
            Vehicle veiculoDoJogador = jogador.CurrentVehicle;
            bool detalhar = _config.DetalharListasDeProximidade;
            var itens = new List<ItemProximo>();

            foreach (Vehicle veiculo in World.GetNearbyVehicles(jogador.Position, RaioDasListas()))
            {
                try
                {
                    if (veiculo == null || !veiculo.Exists() || !veiculo.IsVisible || veiculo.IsDead)
                        continue;
                    if (veiculoDoJogador != null && veiculo == veiculoDoJogador)
                        continue;

                    string descricao = NomeDoVeiculo(veiculo);
                    if (detalhar)
                        descricao += SituacaoDoVeiculo(veiculo);

                    itens.Add(MontarItem(jogador.Position, veiculo.Position, descricao));
                }
                catch (Exception ex)
                {
                    // Um veículo que some no meio da varredura não pode derrubar a lista toda.
                    Log.Erro("Veículo ignorado na lista.", ex);
                }
            }

            FalarLista("Veículos", "Nenhum veículo por perto.", itens);
        }

        private void ListarPortasProximas()
        {
            if (ListaRepetida(Acoes.ListarPortas))
                return;

            Ped jogador = Game.Player.Character;
            bool detalhar = _config.DetalharListasDeProximidade;
            var itens = new List<ItemProximo>();

            foreach (Prop objeto in World.GetNearbyProps(jogador.Position, RaioDasListas()))
            {
                try
                {
                    if (!ObjetoValidoParaLista(objeto, jogador))
                        continue;
                    if (!PortaNoSistemaDoJogo(objeto, out int idDaPorta))
                        continue;

                    string descricao = "Porta ou portão";
                    if (detalhar)
                        descricao += ", " + EstadoDaPorta(idDaPorta);

                    itens.Add(MontarItem(jogador.Position, objeto.Position, descricao));
                }
                catch (Exception ex)
                {
                    Log.Erro("Porta ignorada na lista.", ex);
                }
            }

            FalarLista("Portas", "Nenhuma porta por perto.", itens);
        }

        private void ListarPessoasProximas()
        {
            if (ListaRepetida(Acoes.ListarPessoas))
                return;

            Ped jogador = Game.Player.Character;
            bool detalhar = _config.DetalharListasDeProximidade;
            var itens = new List<ItemProximo>();

            foreach (Ped pessoa in World.GetNearbyPeds(jogador, RaioDasListas()))
            {
                try
                {
                    if (pessoa == null || !pessoa.Exists() || !pessoa.IsVisible || pessoa.IsDead)
                        continue;
                    if (pessoa == jogador)
                        continue;

                    string descricao = QuemEPessoa(pessoa);
                    if (detalhar)
                        descricao += ", " + OQueAPessoaFaz(pessoa);

                    itens.Add(MontarItem(jogador.Position, pessoa.Position, descricao));
                }
                catch (Exception ex)
                {
                    Log.Erro("Pessoa ignorada na lista.", ex);
                }
            }

            FalarLista("Pessoas", "Ninguém por perto.", itens);
        }

        private void ListarObjetosProximos()
        {
            if (ListaRepetida(Acoes.ListarObjetos))
                return;

            Ped jogador = Game.Player.Character;
            var itens = new List<ItemProximo>();

            foreach (Prop objeto in World.GetNearbyProps(jogador.Position, RaioDasListas()))
            {
                try
                {
                    if (!ObjetoValidoParaLista(objeto, jogador))
                        continue;
                    // Portas e portões ficam na lista de portas.
                    if (PortaNoSistemaDoJogo(objeto, out _))
                        continue;

                    itens.Add(MontarItem(jogador.Position, objeto.Position, TamanhoDoObjeto(objeto)));
                }
                catch (Exception ex)
                {
                    Log.Erro("Objeto ignorado na lista.", ex);
                }
            }

            FalarLista("Objetos", "Nenhum objeto por perto.", itens);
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
            float dx = alvo.X - origem.X;
            float dy = alvo.Y - origem.Y;

            return new ItemProximo
            {
                Descricao = descricao,
                DistanciaNoChao = (float)Math.Sqrt(dx * dx + dy * dy),
                DiferencaDeAltura = alvo.Z - origem.Z,
                Direcao = DirecaoNaBussola(dx, dy),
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
                     .Append(FalarMetros(item.DistanciaNoChao))
                     .Append(' ')
                     .Append(item.Direcao);

                // Menos de 2 metros de diferença é o mesmo andar; não vale a fala.
                if (Math.Abs(item.DiferencaDeAltura) >= 2f)
                {
                    texto.Append(", ")
                         .Append(FalarMetros(Math.Abs(item.DiferencaDeAltura)))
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

        private static string FalarMetros(float metros)
        {
            int inteiro = (int)Math.Round(metros);
            if (inteiro <= 1)
                return inteiro == 1 ? "1 metro" : "menos de 1 metro";
            return inteiro + " metros";
        }

        /// <summary>
        /// Direção do alvo em 8 pontos da bússola. No mapa do GTA, Y cresce pro
        /// norte e X cresce pro leste.
        /// </summary>
        private static string DirecaoNaBussola(float dx, float dy)
        {
            // Ângulo medido a partir do norte, no sentido horário (90 = leste).
            double graus = Math.Atan2(dx, dy) * 180.0 / Math.PI;
            if (graus < 0)
                graus += 360.0;

            int setor = (int)Math.Floor((graus + 22.5) / 45.0) % 8;
            switch (setor)
            {
                case 0: return "ao norte";
                case 1: return "a nordeste";
                case 2: return "a leste";
                case 3: return "a sudeste";
                case 4: return "ao sul";
                case 5: return "a sudoeste";
                case 6: return "a oeste";
                default: return "a noroeste";
            }
        }

        // ------------------------------------------------------------------
        // Veículos
        // ------------------------------------------------------------------

        /// <summary>
        /// Nome do veículo vindo do próprio jogo, no idioma dele. Se o jogo não
        /// tiver nome pro modelo, cai pra classe ("Sedã") e, no fim, pra "Veículo",
        /// pra nenhum veículo sumir da lista por falta de nome.
        /// </summary>
        private static string NomeDoVeiculo(Vehicle veiculo)
        {
            string nome = TextoDoJogoValido(() => veiculo.LocalizedName)
                ?? TextoDoJogoValido(() => veiculo.ClassLocalizedName);
            return nome ?? "Veículo";
        }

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
                     .Append(DirecaoNaBussola(frente.X, frente.Y));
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
                string nome = veiculo != null ? NomeDoVeiculo(veiculo) : "veículo";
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
                return "correndo rápido " + DirecaoNaBussola(frente.X, frente.Y);
            if (pessoa.IsRunning)
                return "correndo " + DirecaoNaBussola(frente.X, frente.Y);
            if (pessoa.IsWalking)
                return "andando " + DirecaoNaBussola(frente.X, frente.Y);

            return "parada";
        }

        // ------------------------------------------------------------------
        // Portas e objetos
        // ------------------------------------------------------------------

        private static bool ObjetoValidoParaLista(Prop objeto, Ped jogador)
        {
            return objeto != null
                && objeto.Exists()
                && objeto.IsVisible
                && !objeto.IsAttachedTo(jogador);
        }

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

        /// <summary>
        /// Texto vindo do jogo, ou null quando ele não serve pra ser falado
        /// (vazio, "NULL", "CARNOTFOUND" ou com códigos de formatação "~").
        /// </summary>
        private static string TextoDoJogoValido(Func<string> ler)
        {
            string texto;
            try
            {
                texto = ler();
            }
            catch
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(texto))
                return null;
            texto = texto.Trim();
            if (texto == "NULL" || texto == "CARNOTFOUND" || texto.IndexOf('~') >= 0)
                return null;
            return texto;
        }
    }
}

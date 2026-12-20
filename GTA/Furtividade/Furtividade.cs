using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GtaAcessivel
{
    /// <summary>
    /// Furtividade: avisa quem está vendo o jogador ou desconfiando dele, como o
    /// cone de visão que quem enxerga vê no minimapa nas missões furtivas.
    ///
    /// - Sozinho: liga quando o jogador anda escondido (agachado). Fala só quando
    ///   alguém piora ("Homem te vê, 12 metros, à esquerda"), com um bipe do lado
    ///   dele, e "Ninguém te vendo" quando todos param de ver.
    /// - Ctrl+NumPad 6, um toque: diz agora quem te vê ou desconfia.
    /// - Ctrl+NumPad 6, dois toques: deixa o aviso ligado também de pé.
    /// </summary>
    public partial class ModPrincipal
    {
        private const int IntervaloDaFurtividadeMs = 400;
        private const int JanelaDoToqueDuploDaFurtividadeMs = 350;

        /// <summary>Quem para de ver precisa ficar assim um tempo: de lado, o olhar pisca entre ver e não ver.</summary>
        private const int TempoPraEsquecerOlharMs = 2000;
        private const int TempoPraNinguemVendoMs = 2000;

        /// <summary>Numa mesma varredura, mais avisos que isso viram fila e chegam atrasados.</summary>
        private const int AvisosPorVarredura = 2;
        private const int VigiasNoResumo = 4;

        private readonly Intervalo _varreduraDaFurtividade = new Intervalo(IntervaloDaFurtividadeMs);
        private readonly Dictionary<int, LembrancaDoOlhar> _olharesAvisados = new Dictionary<int, LembrancaDoOlhar>();
        private readonly Persistencia _ninguemVendo = new Persistencia();
        private bool _furtividadeSempre;
        private bool _alguemVendo;
        private bool _estavaEscondido;
        private bool _temToqueDaFurtividade;
        private int _ultimoToqueDaFurtividade;

        /// <summary>O pior olhar já avisado de uma pessoa, e desde quando ela está mais calma que isso.</summary>
        private sealed class LembrancaDoOlhar
        {
            public OlharDoVigia Avisado;
            public int MaisCalmoDesde = -1;
        }

        private void TickFurtividade()
        {
            if (Game.IsPaused || !_varreduraDaFurtividade.Passou(Game.GameTime))
                return;

            Ped eu = Game.Player.Character;
            bool podeVigiar = eu.Exists() && !eu.IsDead && !MomentoDoJogo.JogoNoControle;
            bool aPe = podeVigiar && !eu.IsInVehicle();
            bool escondido = aPe && Function.Call<bool>(Hash.GET_PED_STEALTH_MOVEMENT, eu);
            AvisarSeMudouOJeitoDeAndar(aPe, escondido);

            if (!podeVigiar || !(escondido || _furtividadeSempre))
            {
                EsquecerOlhares();
                return;
            }

            int agora = Game.GameTime;
            List<Vigia> vigias = VigiasPorPerto.Ler(eu);
            AvisarOlharesQuePioraram(eu, vigias, agora);
            AvisarSeNinguemMaisVe(vigias, agora);
        }

        /// <summary>
        /// Quem não enxerga não sabe se o agachar pegou: diz quando muda. Entrar num
        /// veículo ou numa cena também tira do agachado, mas aí não vale a fala.
        /// </summary>
        private void AvisarSeMudouOJeitoDeAndar(bool aPe, bool escondido)
        {
            if (!aPe || escondido == _estavaEscondido)
            {
                if (!aPe)
                    _estavaEscondido = false;
                return;
            }

            _estavaEscondido = escondido;
            Fala.Pedir(escondido ? Texto.De("Andando escondido.") : Texto.De("Andando normal."));
        }

        private void AvisarOlharesQuePioraram(Ped eu, List<Vigia> vigias, int agora)
        {
            var vistos = new HashSet<int>();
            int avisos = 0;
            foreach (Vigia vigia in vigias)
            {
                int handle = vigia.Pessoa.Handle;
                vistos.Add(handle);
                if (!_olharesAvisados.TryGetValue(handle, out LembrancaDoOlhar lembranca))
                {
                    lembranca = new LembrancaDoOlhar { Avisado = OlharDoVigia.Calmo };
                    _olharesAvisados[handle] = lembranca;
                }

                if (vigia.Olhar <= lembranca.Avisado)
                {
                    AcalmarSeDurou(lembranca, vigia.Olhar, agora);
                    continue;
                }

                lembranca.Avisado = vigia.Olhar;
                lembranca.MaisCalmoDesde = -1;
                if (avisos++ < AvisosPorVarredura)
                    AvisarOlhar(eu, vigia);
            }

            // Quem morreu ou saiu do raio não conta mais.
            var sumiram = new List<int>();
            foreach (int handle in _olharesAvisados.Keys)
                if (!vistos.Contains(handle))
                    sumiram.Add(handle);
            foreach (int handle in sumiram)
                _olharesAvisados.Remove(handle);
        }

        private static void AcalmarSeDurou(LembrancaDoOlhar lembranca, OlharDoVigia agoraOlha, int agora)
        {
            if (agoraOlha == lembranca.Avisado)
            {
                lembranca.MaisCalmoDesde = -1;
                return;
            }

            if (lembranca.MaisCalmoDesde < 0)
                lembranca.MaisCalmoDesde = agora;
            else if (agora - lembranca.MaisCalmoDesde >= TempoPraEsquecerOlharMs)
            {
                // Volta a avisar se ele piorar de novo.
                lembranca.Avisado = agoraOlha;
                lembranca.MaisCalmoDesde = -1;
            }
        }

        private void AvisarOlhar(Ped eu, Vigia vigia)
        {
            Vector3 onde = vigia.Pessoa.Position;
            string frase = LeituraDoOlhar.Frase(vigia.Olhar, NomeDePessoa.De(vigia.Pessoa)) + ", " + TextoDePosicao.NoChaoAte(onde) + ".";
            bool achou = vigia.Olhar == OlharDoVigia.Achou;
            Fala.Pedir(frase, achou ? PrioridadeDaFala.Critica : PrioridadeDaFala.Informativa);

            if (vigia.Olhar >= OlharDoVigia.Ve)
            {
                _alguemVendo = true;
                TonsDaFurtividade.Tocar(achou, LadoNoFone(eu, onde));
            }
        }

        private void AvisarSeNinguemMaisVe(List<Vigia> vigias, int agora)
        {
            bool alguemVe = vigias.Exists(v => v.Olhar >= OlharDoVigia.Ve);
            if (!_alguemVendo || !_ninguemVendo.Durou(!alguemVe, agora, TempoPraNinguemVendoMs))
                return;

            _alguemVendo = false;
            _ninguemVendo.Zerar();
            Fala.Pedir(Texto.De("Ninguém te vendo."));
        }

        private void EsquecerOlhares()
        {
            _olharesAvisados.Clear();
            _ninguemVendo.Zerar();
            _alguemVendo = false;
        }

        /// <summary>Ctrl+NumPad 6. Um toque: quem te vê agora. Dois toques: aviso também de pé.</summary>
        private void FurtividadeNaTecla()
        {
            int agora = Relogio.Agora;
            bool toqueDuplo = _temToqueDaFurtividade && agora - _ultimoToqueDaFurtividade <= JanelaDoToqueDuploDaFurtividadeMs;
            if (!toqueDuplo)
            {
                _temToqueDaFurtividade = true;
                _ultimoToqueDaFurtividade = agora;
                FalarQuemTeVe();
                return;
            }

            _temToqueDaFurtividade = false;
            AlternarFurtividadeSempre();
        }

        private void AlternarFurtividadeSempre()
        {
            _furtividadeSempre = !_furtividadeSempre;
            Fala.Pedir(_furtividadeSempre
                ? Texto.De("Aviso de quem te vê sempre ligado.")
                : Texto.De("Aviso de quem te vê só andando escondido."));
        }

        private void FalarQuemTeVe()
        {
            Ped eu = Game.Player.Character;
            if (!eu.Exists())
                return;

            List<Vigia> vigias = VigiasPorPerto.Ler(eu);
            List<Vigia> deOlho = vigias.FindAll(v => v.Olhar > OlharDoVigia.Calmo);
            if (deOlho.Count == 0)
            {
                Fala.Pedir(vigias.Count == 0
                    ? Texto.De("Ninguém te vendo. Nenhum inimigo por perto.")
                    : Texto.De("Ninguém te vendo. {0} por perto.", vigias.Count));
                return;
            }

            // O pior primeiro; no mesmo olhar, o mais perto.
            deOlho.Sort((a, b) => a.Olhar != b.Olhar ? b.Olhar.CompareTo(a.Olhar) : a.Distancia.CompareTo(b.Distancia));
            var partes = new List<string>();
            for (int i = 0; i < deOlho.Count && i < VigiasNoResumo; i++)
                partes.Add(LeituraDoOlhar.Frase(deOlho[i].Olhar, NomeDePessoa.De(deOlho[i].Pessoa))
                    + ", " + TextoDePosicao.NoChaoAte(deOlho[i].Pessoa.Position) + ".");
            if (deOlho.Count > VigiasNoResumo)
                partes.Add(Texto.De("E mais {0}.", deOlho.Count - VigiasNoResumo));
            Fala.Pedir(string.Join(" ", partes));
        }

        /// <summary>-1 esquerda, 1 direita, pelo lado em que a pessoa está.</summary>
        private static float LadoNoFone(Ped eu, Vector3 onde)
        {
            Geometria.LadoDoAlvo(Corpo.De(eu), onde, out float frente, out float direita);
            float total = (float)Math.Sqrt(frente * frente + direita * direita);
            return total < 0.01f ? 0f : Numeros.Limitar(direita / total, -1f, 1f);
        }
    }
}

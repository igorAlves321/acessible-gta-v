using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;

namespace GtaAcessivel
{
    [Flags]
    public enum ResultadoDoTiro
    {
        Nada = 0,
        Acerto = 1,
        Cabeca = 2,
        Morte = 4,
    }

    /// <summary>
    /// Percebe quando o jogador acerta ou mata alguém. Só lê os registros de
    /// dano do jogo, nunca limpa, porque as missões também usam esses registros.
    /// </summary>
    public sealed class RetornoDeTiro
    {
        // O jogo pode levar uns frames pra dizer quem matou.
        private const int EsperaPeloCulpadoMs = 500;

        private sealed class Alvo
        {
            public Ped Pessoa;
            public int UltimoDanoEm;
            public int Saude;
            public int? MorreuEm;
        }

        private readonly Dictionary<int, Alvo> _alvos = new Dictionary<int, Alvo>();
        private int _jogador;

        public void Acompanhar(IEnumerable<Ped> pessoas, Ped jogador)
        {
            foreach (Ped pessoa in pessoas)
                Acompanhar(pessoa, jogador);
        }

        /// <summary>Passa a vigiar quem está vivo. Dano de antes disso não conta como acerto.</summary>
        public void Acompanhar(Ped pessoa, Ped jogador)
        {
            EsquecerSeTrocou(jogador);
            if (_alvos.ContainsKey(pessoa.Handle) || pessoa.IsDead)
                return;

            _alvos[pessoa.Handle] = new Alvo
            {
                Pessoa = pessoa,
                UltimoDanoEm = UltimoDanoDe(jogador, pessoa, out _),
                Saude = Saude(pessoa),
            };
        }

        /// <summary>O que o jogador causou desde a última conferência, somando todos os vigiados.</summary>
        public ResultadoDoTiro Conferir(Ped jogador, int agora)
        {
            EsquecerSeTrocou(jogador);
            ResultadoDoTiro total = ResultadoDoTiro.Nada;
            foreach (Alvo alvo in _alvos.Values.ToList())
            {
                if (!alvo.Pessoa.Exists())
                {
                    _alvos.Remove(alvo.Pessoa.Handle);
                    continue;
                }

                total |= ConferirDano(alvo, jogador);
                if (alvo.Pessoa.IsDead)
                    total |= ConferirMorte(alvo, jogador, agora);
            }

            return total;
        }

        /// <summary>O dano que o personagem novo causou antes da troca, controlado pelo jogo, não é acerto do jogador.</summary>
        private void EsquecerSeTrocou(Ped jogador)
        {
            if (jogador.Handle == _jogador)
                return;

            _jogador = jogador.Handle;
            _alvos.Clear();
        }

        private static ResultadoDoTiro ConferirDano(Alvo alvo, Ped jogador)
        {
            int danoEm = UltimoDanoDe(jogador, alvo.Pessoa, out bool temRegistro);
            int saude = Saude(alvo.Pessoa);

            // Sem registro (versão do jogo que o SHVDN não conhece), vale a vida
            // que caiu em alguém que o jogador já feriu.
            bool acertou = temRegistro
                ? danoEm > alvo.UltimoDanoEm
                : saude < alvo.Saude && alvo.Pessoa.HasBeenDamagedBy(jogador);

            alvo.UltimoDanoEm = danoEm;
            alvo.Saude = saude;

            if (!acertou)
                return ResultadoDoTiro.Nada;

            return FoiNaCabeca(alvo.Pessoa)
                ? ResultadoDoTiro.Acerto | ResultadoDoTiro.Cabeca
                : ResultadoDoTiro.Acerto;
        }

        private ResultadoDoTiro ConferirMorte(Alvo alvo, Ped jogador, int agora)
        {
            int morreuEm = alvo.MorreuEm ?? agora;
            alvo.MorreuEm = morreuEm;

            Entity culpado = alvo.Pessoa.Killer;
            if (culpado == null && agora - morreuEm < EsperaPeloCulpadoMs)
                return ResultadoDoTiro.Nada;

            _alvos.Remove(alvo.Pessoa.Handle);
            return FoiOJogador(culpado, jogador) ? ResultadoDoTiro.Morte : ResultadoDoTiro.Nada;
        }

        /// <summary>O próprio jogador, ou o veículo que ele dirige.</summary>
        private static bool FoiOJogador(Entity culpado, Ped jogador)
        {
            if (culpado == null)
                return false;
            if (culpado == jogador)
                return true;

            Vehicle veiculo = Veiculos.AtualDe(jogador);
            return veiculo != null && culpado == veiculo && veiculo.Driver == jogador;
        }

        /// <summary>Game.GameTime do último dano que o autor causou na vítima, ou 0.</summary>
        private static int UltimoDanoDe(Ped autor, Ped vitima, out bool temRegistro)
        {
            EntityDamageRecord[] registros = vitima.DamageRecords.GetAllDamageRecords();
            temRegistro = registros.Length > 0;

            int ultimo = 0;
            foreach (EntityDamageRecord registro in registros)
            {
                if (registro.Attacker != null && registro.Attacker == autor)
                    ultimo = Math.Max(ultimo, registro.GameTime);
            }

            return ultimo;
        }

        private static int Saude(Ped pessoa) => pessoa.Health + pessoa.Armor;

        private static bool FoiNaCabeca(Ped pessoa)
        {
            var osso = new OutputArgument();
            return Function.Call<bool>(Hash.GET_PED_LAST_DAMAGE_BONE, pessoa, osso)
                && osso.GetResult<int>() == (int)Bone.SkelHead;
        }
    }
}

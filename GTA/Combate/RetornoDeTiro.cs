using System;
using System.Collections.Generic;
using GTA;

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

        // O tiro na cabeça fica registrado num dos dois: SKEL_Head (31086), o osso, ou
        // IK_Head (12844), o ponto em que a cabeça é mirada.
        private const Bone OssoDaCabeca = Bone.SkelHead;
        private const Bone PontoDaCabeca = Bone.IKHead;

        // Quem não aparece na varredura de perto (a cada meio segundo) nem na mira há
        // esse tempo saiu do alcance do jogador: deixa de ser vigiado, senão a lista
        // só cresce. Folga bem maior que a espera pelo culpado, pra uma morte de longe
        // logo depois de sair da mira ainda contar.
        private const int EsquecerSemVerMs = 5000;

        private sealed class Alvo
        {
            public Ped Pessoa;
            public int UltimoDanoEm;
            public int Saude;
            public int? MorreuEm;
            public int VistoEm;
            public bool Encerrado;
        }

        private readonly Dictionary<int, Alvo> _alvos = new Dictionary<int, Alvo>();

        // Reaproveitada a cada conferência, pra não alocar uma lista a cada 100 ms.
        private readonly List<int> _saem = new List<int>();
        private int _jogador;

        public void Acompanhar(Ped[] pessoas, Ped jogador, int agora)
        {
            foreach (Ped pessoa in pessoas)
                Acompanhar(pessoa, jogador, agora);
        }

        /// <summary>Passa a vigiar quem está vivo. Dano de antes disso não conta como acerto.</summary>
        public void Acompanhar(Ped pessoa, Ped jogador, int agora)
        {
            EsquecerSeTrocou(jogador);
            if (_alvos.TryGetValue(pessoa.Handle, out Alvo conhecido))
            {
                conhecido.VistoEm = agora;
                return;
            }

            if (pessoa.IsDead)
                return;

            _alvos[pessoa.Handle] = new Alvo
            {
                Pessoa = pessoa,
                UltimoDanoEm = UltimoDanoDe(jogador, pessoa, out _),
                Saude = Saude(pessoa),
                VistoEm = agora,
            };
        }

        /// <summary>O que o jogador causou desde a última conferência, somando todos os vigiados.</summary>
        public ResultadoDoTiro Conferir(Ped jogador, int agora)
        {
            EsquecerSeTrocou(jogador);
            ResultadoDoTiro total = ResultadoDoTiro.Nada;
            foreach (KeyValuePair<int, Alvo> par in _alvos)
            {
                Alvo alvo = par.Value;
                if (!alvo.Pessoa.Exists() || agora - alvo.VistoEm > EsquecerSemVerMs)
                {
                    _saem.Add(par.Key);
                    continue;
                }

                total |= ConferirDano(alvo, jogador);
                if (alvo.Pessoa.IsDead)
                    total |= ConferirMorte(alvo, jogador, agora);
                if (alvo.Encerrado)
                    _saem.Add(par.Key);
            }

            foreach (int handle in _saem)
                _alvos.Remove(handle);
            _saem.Clear();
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

        private static ResultadoDoTiro ConferirMorte(Alvo alvo, Ped jogador, int agora)
        {
            int morreuEm = alvo.MorreuEm ?? agora;
            alvo.MorreuEm = morreuEm;

            Entity culpado = alvo.Pessoa.Killer;
            if (culpado == null && agora - morreuEm < EsperaPeloCulpadoMs)
                return ResultadoDoTiro.Nada;

            alvo.Encerrado = true;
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
            PedBone osso = pessoa.Bones.LastDamaged;

            // A comparação é pelo índice do osso no corpo, que é -1 quando ele não existe:
            // num bicho sem um dos dois, -1 igual a -1 viraria tiro na cabeça.
            return osso.IsValid && (osso == OssoDaCabeca || osso == PontoDaCabeca);
        }
    }
}

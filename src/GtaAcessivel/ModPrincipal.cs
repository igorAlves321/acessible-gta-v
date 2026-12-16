using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using GtaAcessivel.Nucleo;
using GtaAcessivel.Recursos;

namespace GtaAcessivel
{
    /// <summary>
    /// Ponto de entrada do mod. O Script Hook V .NET cria esta classe sozinho
    /// quando o jogo carrega os scripts.
    /// </summary>
    public class ModPrincipal : Script
    {
        private Configuracao _config;
        private Teclas _teclas;
        private readonly List<IRecurso> _recursos = new List<IRecurso>();
        private bool _anunciado;

        public ModPrincipal()
        {
            Log.Limpar();
            Log.Info("Iniciando o GTA Acessível.");

            _config = Configuracao.Carregar();
            _teclas = new Teclas(_config);
            Fala.Iniciar(_config.UsarSapiSeNaoHouverLeitor);

            // Registre aqui cada recurso novo.
            _recursos.Add(new Localizacao());

            Tick += AoTick;
            KeyDown += AoApertarTecla;
            Aborted += AoEncerrar;
        }

        private void AoTick(object sender, EventArgs e)
        {
            // Espera a tela de carregamento acabar antes de anunciar.
            if (!_anunciado && !Game.IsLoading && Game.Player.Character.Exists())
            {
                _anunciado = true;
                if (_config.AnunciarAoCarregar)
                    Fala.Falar("GTA Acessível carregado.");
            }

            foreach (var recurso in _recursos)
            {
                try
                {
                    recurso.AoTick();
                }
                catch (Exception ex)
                {
                    Log.Erro("Erro no recurso " + recurso.GetType().Name + ".", ex);
                }
            }
        }

        private void AoApertarTecla(object sender, KeyEventArgs e)
        {
            string acao = _teclas.AcaoDe(e);
            if (acao == null)
                return;

            if (acao == Acoes.RecarregarConfiguracao)
            {
                _config = Configuracao.Carregar();
                _teclas = new Teclas(_config);
                Fala.Falar("Configuração recarregada.");
                return;
            }

            foreach (var recurso in _recursos)
            {
                try
                {
                    if (recurso.AoAcionar(acao))
                        return;
                }
                catch (Exception ex)
                {
                    Log.Erro("Erro no recurso " + recurso.GetType().Name + " na ação " + acao + ".", ex);
                    Fala.Falar("Erro ao executar " + acao + ".");
                    return;
                }
            }
        }

        private void AoEncerrar(object sender, EventArgs e)
        {
            Log.Info("Encerrando o GTA Acessível.");
            Fala.Encerrar();
        }
    }
}

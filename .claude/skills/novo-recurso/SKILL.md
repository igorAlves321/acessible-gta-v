---
name: novo-recurso
description: Criar um recurso novo no GTA Acessível (ex. falar o que tem por perto, a velocidade do carro, a vida do jogador). Use sempre que a tarefa adiciona uma funcionalidade que o jogador aciona por tecla ou que roda sozinha no tick.
---

# Criar um recurso

1. **Arquivo próprio em `GTA/`**, nome do recurso em português (`Velocimetro.cs`, `Saude.cs`), com `public partial class ModPrincipal` no namespace `GtaAcessivel`. Nada de lógica nova dentro do `ModPrincipal.cs`. Antes, veja na tabela de "Como o código é escrito" do `CLAUDE.md` o que o `Core` já faz e reaproveite.
2. **Ação por tecla:**
   - Adicione a constante em `Acoes` (`Configuracao.cs`), com o mesmo texto do nome.
   - Adicione a tecla padrão em `Configuracao.Teclas` (veja a skill `nova-tecla`).
   - Adicione uma linha em `LigarAcoes` do `ModPrincipal.cs`, apontando pra um método privado do recurso (`FalarVelocidade`).
3. **Recurso que roda sozinho:** crie um método `TickNomeDoRecurso()` no arquivo do recurso e acrescente uma linha em `CriarPartesDoTick`, no `ModPrincipal.cs`: o `ParteDoTick` já cuida do erro. Use um `Intervalo` com `Game.GameTime` pra não rodar todo frame.
4. **Fala:** `Fala.Pedir(texto)` pra resposta de tecla, `PrioridadeDaFala.Critica` pra perigo, `PrioridadeDaFala.Ambiente` pra informação de fundo. Frase curta, o mais importante primeiro.
5. **Natives:** siga a skill `usar-native`.
6. **Docs:** linha no `CHANGELOG.md`; tecla nova na tabela de teclas e no exemplo de config do README.
7. **Build:** `dotnet build -c Release` com 0 erros.
8. **Entrega:** diga quais teclas testar no jogo e o que deveria ser falado. Não dá pra testar no jogo daqui.

Escreva o código do zero. Nada do GTA11y nem do gta11y-revo.

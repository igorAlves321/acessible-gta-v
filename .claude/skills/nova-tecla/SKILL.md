---
name: nova-tecla
description: Adicionar ou mudar uma tecla do GTA Acessível. Use quando uma ação nova precisa de tecla, quando alguém quer trocar a tecla padrão, ou quando duas ações brigam pela mesma tecla.
---

# Teclas

- O padrão é o teclado numérico, como no gta11y-revo: NumPad 0 a 9, Decimal, Divide, Multiply, Add, Subtract, com Ctrl ou Shift pra variações.
- Escreva no formato que `Teclas.TentarLer` entende: nome do enum `System.Windows.Forms.Keys` (`NumPad0`, `Decimal`, `F9`), com `Ctrl+`, `Shift+` ou `Alt+` na frente.
- **Ocupadas hoje:** `NumPad0`, `Ctrl+NumPad0`, `Ctrl+NumPad2`, `Ctrl+Shift+NumPad0`. Confira `Configuracao.Teclas` antes, porque a lista cresce.
- Não use tecla que o jogo usa por padrão a pé ou dirigindo (WASD, Shift, Ctrl sozinho, Espaço, E, F, Q, R, Tab, Alt sozinho, setas).
- Mudar a tecla padrão **não muda** a de quem já tem `gtaAcessivel.json`: o arquivo salvo ganha. A `Configuracao.Carregar` só preenche ações que faltam. Se a mudança for importante, avise no `CHANGELOG.md`.
- Atualize a tabela de teclas e o exemplo de config no README.

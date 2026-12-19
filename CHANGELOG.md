# Mudanças

## 0.1.0 (não testada no jogo)

- Base do mod em C# com Script Hook V .NET 3, Tolk e NAudio, organizada como o gta11y-revo: pasta `GTA/` com o projeto, `Core/` com fala, sons, log e teclas, um script principal em classe parcial e um arquivo por recurso.
- Fala com prioridade: os recursos pedem fala durante o frame e ela sai toda no fim, sem uma cortar a outra.
- NumPad 0: rua, cruzamento, bairro e dinheiro.
- Ctrl+NumPad 0: data e hora do jogo.
- Ctrl+NumPad 2: liga e desliga as teclas do mod.
- Ctrl+Shift+NumPad 0: recarrega a configuração.
- Aviso por voz quando o jogo começa a entrar no GTA Online: "não é possível jogar online com o mod ligado".
- IniciadorGtaAcessivel.exe: abre o GTA V falando, e quando o jogo fecha diz se foi porque entrou no Online.
- Integração com Claude Code: CLAUDE.md, agentes, skills e regras em `.claude/`.
- Workflows do GitHub: build a cada push e PR, e Claude Code ao escrever @claude.
- Modelos de issue em português.
- Configuração e log em `Documentos\Rockstar Games\GTA V\ModSettings`.

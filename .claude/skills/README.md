# Skills e agentes do GTA Acessível

Tudo aqui vem junto com o `git clone` e funciona no Claude Code aberto na pasta do repo.

## Skills: carregam sozinhas

Uma skill entra quando a tarefa bate com a descrição dela. Pra forçar, digite `/nome-da-skill`.

- `novo-recurso`: criar um recurso novo (arquivo em `GTA/`, ação, tecla, changelog).
- `nova-tecla`: adicionar ou mudar uma tecla sem quebrar a configuração de quem já usa.
- `usar-native`: chamar um native do jogo do jeito certo (thread, `OutputArgument`, texto traduzido).

## Agentes: chame pelo nome

- `gta-implementador`: escreve o recurso ou a correção.
- `gta-revisor`: revisa o diff contra as regras do `CLAUDE.md`. Não edita.
- `pesquisador-natives`: descobre qual native ou API do SHVDN usar. Não edita.

Exemplo: "usa o pesquisador-natives pra achar como saber a velocidade do carro", depois "usa o gta-implementador pra criar um recurso que fala a velocidade no NumPad 9", e no fim "usa o gta-revisor no meu diff contra origin/main".

Três coisas pra lembrar:

1. O agente não vê a sua conversa. Passe o contexto no pedido.
2. Agente não chama agente. Quem encadeia é você.
3. Depois de puxar mudança em agente ou skill, feche e abra o Claude Code de novo.

## Regras por arquivo

`.claude/rules/` tem lembretes curtos que carregam quando certos arquivos são abertos: fala, código de terceiros e natives.

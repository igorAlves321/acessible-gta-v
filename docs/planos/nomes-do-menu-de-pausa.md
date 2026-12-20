# Nomes das opções do menu de pausa

Feito pras abas, categorias, configurações e teclas. Este arquivo guarda como foi e o que falta.

## Como ficou

O plano era tirar as chaves dos textos do `pausemenu.xml` da cópia do jogo. Não deu: na versão 3889 o extrator acha a chave AES no `GTA5.exe`, mas não acha as outras. Os nomes então são nossos, em português, anotados passando pelo menu e conferindo com a tela. Nada veio do gta11y-revo nem do XML do FiveM, que não têm licença pra isso.

- O jogo diz a tela e o número da linha (`GET_MENU_LAYOUT_CHANGED_EVENT_DETAILS`). O log anota cada um.
- O valor vem de `Game.GetProfileSetting`, com os números da documentação pública do FiveM (profile settings). O jogo só grava ao fechar o menu, então o mod segue os toques e confere no fim.
- A tecla de cada comando vem de `GET_CONTROL_INSTRUCTIONAL_BUTTONS_STRING`.

## O conteúdo das abas

- **Resumo:** `Screen.SubtitleMessage` e `Screen.HelpTextMessage` do SHVDN 3.7.0-nightly, guardados enquanto o jogo roda. O jogo só diz se o texto existe (`DOES_LATEST_BRIEF_STRING_EXIST`), e não o que ele diz.
- **Estatísticas:** `STAT_GET_INT` e `STAT_GET_FLOAT`, com os nomes de github.com/nikankad/GtaVEditor (Apache-2.0).
- **Repetir missão:** globals da versão 3889, de github.com/calamity-inc/GTA-V-Decompiled-Scripts.
- **Gráficos:** `settings.xml`, em Documentos\Rockstar Games\GTA V.

Código vazado da Rockstar não entra aqui, nem projeto feito a partir dele.

## O que falta

1. O texto das notificações e o nome de cada jogo salvo: não achamos jeito público de ler.
2. O valor das opções de salvamento, do Rockstar Editor, da estação de rádio, da frequência das mensagens e da suavização do mouse. Nenhuma fonte pública diz em que número do perfil o jogo grava cada uma. A exceção é a suavização do mouse, que o FiveM diz ser o 761, mas sem a faixa dos valores. Pra descobrir no jogo, o `MudancasNoPerfil` anota os números de 0 a 1023 ao abrir o menu e, depois que o jogo grava, escreve no log os que mudaram (`Perfil do jogo: o número 761: 5 para 6.`). O teste:
   - Abra o menu de pausa, mude só uma dessas opções, um passo, e feche o menu.
   - Procure a linha no `gtaAcessivel.log`. Repita passando por todos os valores da opção, pra saber o que cada número quer dizer.
   - Se outra coisa mudar junto, pode aparecer mais de uma linha. O número certo é o que se repete a cada passo.
   - Com o número e os valores, a opção sai de `OpcaoSoLida` e vira `OpcaoDoJogo` em `ConfiguracoesDoJogo`.
   - Confira também os números 800 a 806, que foram descobertos no jogo e não estão na lista do FiveM.
3. A tecla secundária na tela de configurar teclas.
4. Conferir os números numa versão nova do jogo. Se mudarem, as linhas do log mostram os novos.

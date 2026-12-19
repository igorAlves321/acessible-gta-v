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
2. O valor das opções de salvamento, do Rockstar Editor e da estação de rádio.
3. A tecla secundária na tela de configurar teclas.
4. Conferir os números numa versão nova do jogo. Se mudarem, as linhas do log mostram os novos.

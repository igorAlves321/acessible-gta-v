# Correções da validação: o que testar no jogo

Estas correções vieram da conferência dos natives e das validações (`auditoria-revo.md` e as revisões seguintes). Nada foi testado no jogo. Muita coisa grava uma linha no log (`ModSettings\gtaAcessivel.log`). Mande o log junto quando algo sair errado, e também quando um item abaixo pedir pra conferir o log.

## Fala e leitor de tela

1. **Rumo depois de resposta longa (NVDA rápido):** ligue "Avisar rumo novo", aperte uma tecla de resposta longa (NumPad 0, por exemplo) e gire o personagem logo depois. O rumo tem que sair assim que a fala acabar, sem demora e sem sumir.
2. **Avisos a pé:** ande perto de portas e lojas. Os avisos não podem cortar as respostas de tecla.
3. **Aviso crítico longo, de preferência com voz lenta:** ele não pode ser cortado por um aviso automático comum nos primeiros segundos.
4. **Leitor que cai:** com o mod rodando e a voz do Windows desligada no json, feche o NVDA.
   - O log tem que ter só uma linha da fala recusada, e não uma por aviso.
   - Abra o NVDA de novo: o mod tem que voltar a falar.
5. **Tecla inválida:** ponha "5" ou "Xyz" numa tecla do `gtaAcessivel.json` e recarregue (Ctrl+Shift+NumPad 0). Tem que falar "Tecla inválida no gtaAcessivel.json: nome da ação. Veja o log."
6. **F11 (recarregar o mod):** não pode falar nenhum erro.

## Sistema e menus

1. **NumPad Mais e Menos:** passam pelos marcadores de sempre e não falam marcador escondido do mapa.
2. **Menu de pausa do mod:** feche com Esc numa missão em câmera lenta e fora dela. O jogo tem que voltar à velocidade de antes.
3. **Celular aberto:** apertar P ou Start não pode abrir o menu de pausa por cima.
4. **Celular:** contatos, mensagens e a linha focada são lidos como antes. Se o mod disser que não conhece a versão do jogo, mande o log.

## Navegação

1. **Curva a curva:** confira no log a "distância crua" e a "convertida". A convertida tem que bater com a distância de verdade até a curva. Se ainda parecer 10 vezes maior ou menor, avise.
2. **Curvas seguidas:** num trecho com duas curvas pro mesmo lado perto uma da outra, as duas têm que ser ditas.
3. **Menu Navegação, "Próxima curva":** número redondo ("350 metros", nunca "347"). Acima de 1 km, "1 quilômetro" ou "2,4 quilômetros".
4. **Menu Veículo:**
   - "Pneus" numa moto com o pneu de trás furado.
   - Num caminhão de muitas rodas, "nenhum furado, 2 rodas sem informação".
   - "Rádio" com o rádio desligado deve dizer "desligado".
5. **Radar:** os veículos continuam com nome.
6. **Aviso de queda a pé:** parado em cima de um carro ou de um contêiner, o aviso não pode ficar estranho.

## Veículos e piloto

1. **Veículo indestrutível** (menu Funções):
   - Ligue, bata, dê soco no carro e atire. Ele não pode perder vida.
   - No log tem que aparecer "Veículo indestrutível: protegendo ...".
   - Desça: o carro volta a levar dano e as rodas voltam a quebrar.
   - Anote o que aparece em "roda quebra lida".
2. **Waypoint longe, num morro (Chiliad):**
   - Ligue o piloto (NumPad asterisco) e o curva a curva: a rota e a distância têm que fazer sentido.
   - Teste também o táxi de helicóptero e o voo até o waypoint.
   - Perto, nada muda.
   - Waypoint longe no mar, indo de barco (piloto e mordomo de barco): o barco tem que ir até lá.
3. **Perseguição:** siga um carro no estilo Corrida e desligue. Depois, ligue o piloto comum até um waypoint: ele tem que dirigir calmo.
4. **Pouso com o piloto de avião:** "Baixando o trem de pouso" sai como antes.
5. **Pro bPrecise e pra beira da rua:** depois de alguns pousos e de um tempo dirigindo com o assistente, mande o log. As linhas "Pouso em ..." e "Beira da rua: ..." decidem se o avião precisa de pouso preciso e se o lado da rua está certo.

## Combate e seguranças

1. **Grupo cheio:**
   - Com o Chop ou um companheiro de missão, chame seguranças até passar de 7 no grupo.
   - O seguinte tem que ser recusado com "Seu grupo está cheio: não cabe mais um segurança.", e nenhum segurança aparece.
   - Se a recusa vier com menos de 7 no grupo, avise: o jogo está contando você junto.
2. **Reunião com o grupo cheio:** num carro, com um segurança fora do grupo, mande trazer a equipe. Ele não pode ser posto no carro nem contado como "perto de você".
3. **"Não conseguiu seguir você":** essa fala tem que ser rara. Se aparecer sempre, a conferência do grupo está cedo demais.
4. **Mira presa:** inimigo bem no centro da mira tem que ser achado. Tiro na cabeça toca o som de cabeça.
5. **Resgate de barco:** o barco só ancora onde o jogo deixa. Se não ancorar, ele espera do mesmo jeito.
6. **Procurado pelo menu Funções:** subir e zerar as estrelas funciona igual a antes.

## Tumulto, morte e prisão

1. **Polícia no tumulto:** a viatura vem até o lugar.
2. **"Prende brigões":** a fala é "Polícia abordando um brigão: ...". Veja se o policial chega a algemar.
3. **Brigão de mãos vazias contra armado:** ele encara em vez de fugir.
4. **Gangue amiga** (de Franklin, por exemplo) não entra como brigão.
5. **Mãos pra cima com a polícia:** o piloto e os seguranças dizem "A polícia está prendendo você.", e "Preso." só vem na tela de preso.
6. **Morrer numa missão:** "Morto. Missão falhou." **Ser preso numa missão:** "Preso. Missão falhou." **Concluir e morrer logo depois:** só "Missão concluída." e depois "Morto.".
7. **Comer, beber e fumar:** o gesto acontece. Se não acontecer, o log diz o nome do cenário.

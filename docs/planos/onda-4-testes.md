# Onda 4: o que testar no jogo

Nada desta onda foi testado no jogo. Os menus funcionam como sempre: NumPad 7 e 9 trocam de menu, 1 e 3 andam, 2 escolhe. No controle, segure R3 e aperte R1. Muita coisa grava uma linha no log (`ModSettings\gtaAcessivel.log`): mande o log junto quando algo sair errado.

## Navegação e mundo

1. **Menu Mundo, no fim:** "Avisar rua nova", "Avisar bairro novo", "Avisar rumo novo" e "Avisar área restrita". No foco, cada um diz "ligado" ou "desligado".
   - Dirigindo: deve falar só o nome da rua nova uns 2,5 s depois de entrar nela, e o bairro ao mudar.
   - A pé, parado numa esquina ou num sinal: não deve falar rua nenhuma.
   - Rumo, que vem desligado: ao virar a pé, diz "nordeste". Fica calado caindo e entrando no carro.
2. **Área restrita:** chegando perto do Fort Zancudo ou da penitenciária, deve dizer "Fort Zancudo, área restrita, a oeste, a menos de N metros." Ao entrar: "Entrou em área restrita". Ao sair: "Saiu da área restrita". No aeroporto deve ficar calado. Morrer perto da base não deve dizer que saiu.
3. **Procurado:** ganhando estrelas, deve dizer "Procurado: 1 estrela." Quando elas acabam: "A polícia parou de procurar você." Subir ou baixar as estrelas pelo menu Funções não deve repetir a fala. A opção fica no menu Jogador.
4. **NumPad 6 detalhado** (`DetalharListasDeProximidade`): deve dizer "Homem, armado com Pistola" e "Mulher, ferida".
5. **Curva a curva** (NumPad ponto duas vezes, dirigindo):
   - A 120 km/h, o primeiro aviso deve vir perto de 250 m.
   - Contra a rota, deve dizer "Dê meia-volta". De ré ou de barco, nunca.
   - Confira no log se a distância do GPS do jogo está em metros. Se parecer 10 vezes maior, avise.
6. **Menu Veículo:** Tipo, Classe, Sirene (num carro de polícia) e Rádio. **Menu Jogador:** "Ar debaixo d'água", mergulhando.

## Direção e veículos

1. **Água à frente:** dirija devagar até um píer. Deve dizer "Água à frente". No Assistivo ele freia e segura com o freio de mão. Numa rampa de barco, o carro não deve descer até a água. Em cima de ponte, não deve dizer nada.
2. **Queda à frente:** na beira de um barranco, deve dizer "Queda à frente". Num viaduto ou elevado em curva a mais de 100 km/h, não deve dizer nada. Esse é o ponto mais delicado da onda.
3. **Ctrl+NumPad 4, levar o carro pra rua:** com o carro atolado fora da rua, deve dizer "Na rua: Grove Street, sentido norte." Recusa com motivo a pé, andando, no ar e com o piloto ligado. Teste também com um ônibus parado na faixa.
4. **Piloto (NumPad asterisco)** até um waypoint numa rua comum: deve dizer "Chegando. Vou encostar na beira da rua." e depois "Carro estacionado na beira da rua...".
5. **Menu Criar veículo**, no fim da lista de categorias:
   - "Entrar no veículo criado" põe você ao volante.
   - "Mordomo traz o veículo" só vale com o mordomo chamado.
6. **Menu Funções:**
   - "Rádio sempre desligado": dê a partida, desligue e ligue de novo o motor. O rádio deve ficar mudo a cada vez.
   - "Veículo indestrutível": o carro não explode.
7. **Menu Direção:** "Tons do assistente" e "Volume dos tons do assistente".

## Aviões

Use um Velum ou um Duster (trem fixo) e um Luxor ou um Shamal (trem que sobe e desce).

1. **Parado no pátio de Sandy Shores, com um waypoint longe:** aperte NumPad asterisco. O avião deve ir pelo chão até a cabeceira, decolar, voar e pousar na pista mais perto do waypoint. No avião de trem retrátil, deve dizer "Baixando o trem de pouso".
2. **Já alinhado na pista:** decola direto. **Sem waypoint:** recusa.
3. **Pouso que falha:** deve dizer "Arremetendo", se afastar e tentar até 3 vezes, depois circular.
4. **Menu Piloto, "Pousar o avião":** pousa na pista mais perto. Escolhendo de novo, tenta outra pista, até dizer "Não há outra pista conferida".
5. **Casos que não podem acontecer:**
   - Marcar um waypoint com o avião já rodando na pista não pode fazer ele decolar.
   - Parando fora da pista, deve dizer "Parou fora da pista".
   - As setas de velocidade no chão devem dizer "Agora não dá pra mudar a velocidade."
6. **Desligar em cada fase:** o avião volta pra você, sem tarefa presa.
7. **Menu Voos:** os voos antigos devem falar igual a antes.

## Combate e seguranças

1. **Menu Seguranças, "Estilo de combate":**
   - Com "colado em mim" e a ordem "Fiquem aqui", eles lutam do posto. Com "Me sigam", lutam perto de você.
   - Volte pro "equilibrado" e confira se lutam como antes.
   - Veja se o "agressivo" é diferente o bastante.
2. **"Seguranças invencíveis"** e o aviso de vida: "Segurança 2, metade da vida."
3. **"Cessar fogo"** no meio de uma luta: os seguranças param de atirar. Uns 10 segundos depois do último inimigo, deve dizer "O perigo passou".
4. **Menu Combate:**
   - "Tom da inclinação da mira": mirando a pé, toca um bipe por degrau e não se embola com o radar.
   - "Munição infinita", "Jogador invencível" e "Polícia ignora você": teste cada um também depois de morrer, de trocar de personagem e de apertar F11.

## Sistema

1. **Caixa de ajuda** ("Aperte E pra..."): é lida uma vez quando aparece. A opção "Ler ajuda" fica no menu Legendas.
2. **Fim de missão:**
   - Morrer numa missão deve dizer "Morto. Missão falhou.". Fora de missão, só "Morto.".
   - Ser preso: "Preso.".
   - Concluir uma missão: "Missão concluída.".
   - Outras falhas, como um parceiro morrer, ficam caladas de propósito.
   - Teste também um minijogo (dardos, golfe): não pode dizer nada errado.
3. **Menu Configurações**, antes do Idioma:
   - Raio e limite das listas, detalhe, alcance e volume do radar.
   - "Menu pelo controle" não desliga quando você está no controle.
4. **Leitor de tela:** com o jogo aberto, feche o NVDA e abra de novo. O mod deve voltar a falar pelo NVDA em uns 15 segundos.
5. **Menu de pausa:** na aba Configurações, deve dizer "Controle, 1 de 12". Se o log disser "não bate", a posição some, e isso está certo.

## A pé e extras

1. **Itens no chão** (Avisos a pé, "Itens"):
   - Deve dizer "Colete pra pegar, 4 metros, à esquerda".
   - Veja no log se apareceu "Modelo de item de pegar não existe".
2. **"Bipe até o item":**
   - O bipe guia até o item e, a 2 metros, diz "Colete aqui.".
   - Com dois itens juntos, não pode ficar pulando entre eles.
3. **"Trânsito dirigindo":** um carro vindo rápido de lado deve ser avisado. Carros freando atrás de você no sinal não podem gerar aviso.
4. **Tumulto:**
   - "Comentário do tumulto" (desligado, breve, detalhado) e o boletim "Novidade no tumulto: ...".
   - "Alguém sacou arma".
   - Os alarmes de carro devem calar ao parar o tumulto.
5. **"Fogo perto vira incêndio":** um molotov no mato, no campo, deve dizer "O fogo pegou no mato...".

## Ficou de fora desta onda

- **Escada de mão a 5 metros:** o jogo não tem um jeito confiável de achar.
- **App indisponível no celular** e **posição das opções dentro de cada categoria do menu de pausa:** precisariam ler a memória do jogo sem certeza.
- **Motivo da falha da missão:** o jogo só desenha na tela.
- **Aeroporto como área restrita:** precisa confirmar no jogo se dá estrela.

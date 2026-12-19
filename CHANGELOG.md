# Mudanças

## Próxima versão (não testada no jogo)

- NumPad 4, 5, 6 e 8: listas de veículos, portas e portões, pessoas e objetos por perto, do mais perto pro mais longe, com distância, direção e altura. Nome do veículo vindo do jogo; nada sai da lista por falta de nome.
- Configuração nova: raio das listas, limite de itens lidos (o resto é contado) e a opção de dizer o que pessoas e veículos estão fazendo.
- NumPad asterisco: piloto automático de carro. Vai até o waypoint ou passeia se não tiver um, troca de destino se o waypoint mudar, refaz a rota se travar e avisa na chegada. Setas esquerda e direita mudam a velocidade de 10 em 10 km/h.
- NumPad Mais e NumPad Menos: andam pelos marcadores do mapa, falam nome, distância e direção, marcam o waypoint e ligam o bipe até o marcador.
- NumPad ponto: um toque fala pra onde você está virado; dois toques ligam e desligam o bipe que guia até o waypoint ou o marcador mais perto.
- Ctrl+NumPad asterisco: assistente de direção no modo Assistivo. Calcula o tempo até bater no que está à frente, avisa com um tom que sobe, zumbe e freia sozinho antes da batida, e segura o acelerador quando você está parado colado num obstáculo (com um ronco grave). Tons e volume configuráveis.
- Navegação curva a curva: dirigindo com o bipe do alvo ligado, fala "Vire à esquerda em 120 metros" e "Vire à esquerda agora", pela rota do GPS do jogo. Dá pra desligar com `NavegacaoCurvaACurva` na configuração.
- Esc: abre o menu de pausa sem pausar, pro mod ler. Fala abrir e fechar, o nome da aba na barra de abas e "Item desconhecido" nas opções, que ainda não têm nome mapeado. O P continua com o pause normal.
- Idiomas: o mod fala em português, inglês ou espanhol, pelo idioma do Windows ou pela escolha no menu novo "Idioma" (NumPad 7 ou 9, e NumPad 2 troca). Cada idioma é um arquivo de texto em `scripts\GtaAcessivel\idiomas\`.
- Correção: fechar o celular dava erro no leitor.
- Leitor do celular: diz o nome de cada app, contato, mensagem, e-mail, ajuste e item da checklist, lê o texto das mensagens e dos e-mails que você abre, e diz com quem é a ligação. Ao guardar, diz "Celular guardado".
- Ligações: o mod lê as opções do contato (bombeiros, ambulância e polícia no serviço de emergência), as perguntas de sim ou não com a tecla de cada uma, quem está ligando e o menu de alguns contatos. Nas mensagens que pedem resposta, avisa que Enter aceita e Esc recusa.
- Com o jogo em outro idioma, as opções do celular e os marcadores comuns do mapa saem traduzidos; os nomes próprios ficam como são.
- Guardar o celular não diz mais "desarmado" se você já estava desarmado antes de pegar ele.
- Configuração nova: `LeitorDeMenuECelular` liga e desliga os dois leitores.
- Os nomes das abas do menu de pausa agora vêm do texto do próprio jogo, no idioma dele.
- ExtratorGtaAcessivel.exe: programa de linha de comando que tira o `pausemenu.xml` dos `.rpf` da cópia do jogo, achando as chaves no GTA5.exe. Fala tudo em texto simples pro leitor de tela.
- Radar de bipes: esquerda, frente, direita e atrás (andando de ré), a pé e no carro. Ritmo pela distância, nota pelo tipo (pessoa, carro andando, carro parado, parede, obstáculo baixo), lado pelo fone, e a nota sobe ou desce quando a coisa se aproxima ou se afasta. Configurável em `Radar` no `gtaAcessivel.json`.
- NumPad Barra: um toque fala o que tem em volta, dois toques varrem a frente atrás de passagem, segurar fala onde você está e pra onde está virado.
- Ctrl+NumPad Barra: liga e desliga o radar.
- Menu do mod, só na fala: NumPad 7 e 9 trocam de menu (Jogador, Veículo, Mundo), NumPad 1 e 3 andam nos itens (vida, colete, procurado, munição, velocidade, motor, clima...) e NumPad 2 acompanha um item, que passa a ser falado sozinho quando muda.
- Combate: avisa quantos inimigos há por perto e onde está o mais próximo, com bipe do lado de cada um; diz quem está na mira; toca sons de acerto, tiro na cabeça e morte; fala a arma e a munição ao trocar e avisa pente baixo, pente vazio e fim da munição. Menu "Combate" novo, com a opção de prender a mira no inimigo (desligada).
- Avisos a pé: queda, barranco, água funda e veículo vindo na sua direção, com fala e tom próprio; entrada e saída de lugar fechado e de escada de mão; e, se você ligar, portas e itens por perto. Tudo se liga e desliga no menu "Avisos a pé".
- Piloto automático também a pé, de helicóptero, de avião (já voando) e de barco, com altitude nas setas pra cima e pra baixo. Em qualquer jeito, ele desliga e avisa se você morrer, for preso ou o jogo assumir o controle.
- Assistente de direção: avisos de saída da pista, contramão, cruzamento, curva forte e carro preso, cada um com sua opção. Modo Completo novo (Ctrl+NumPad asterisco): você acelera, e ele segura a faixa, reduz antes das curvas e mantém distância do carro da frente; mexer no volante devolve o controle. Menu "Direção" novo, com o comando de encostar o carro.
- Menus Teleporte, Criar veículo e Funções (reparar, desvirar, vida e colete, nível de procurado, waypoint aqui). Segurar o NumPad 2 vale um toque só.
- Menu "Seguranças": chamar seguranças que seguem e defendem você, e um mordomo que traz um veículo ou dirige até o waypoint.
- Menu "Extras": tumulto na rua em quatro fases, aviso de fogo por perto e no seu veículo, comando de apagar fogo, refrigerante e cerveja.
- Aviso crítico (queda, piloto, perigo) não é mais cortado por uma fala automática comum logo depois. A resposta a uma tecla continua saindo na hora.
- O bipe que guia até o alvo agora são dois toques curtos, pra não ser confundido com uma pessoa no radar nem com o aviso do assistente de direção.
- Erro no `gtaAcessivel.json` agora é falado, o mod guarda uma cópia do arquivo e, ao recarregar, continua com a configuração de antes.
- Com o celular na mão, as setas não mudam mais a velocidade do piloto.
- Código reorganizado em peças reutilizáveis (`GTA/Core/`) e radar dividido por assunto (`GTA/Radar/`). As teclas e a configuração continuam iguais. O que muda no que se ouve:
  - A 1 metro do waypoint ou do marcador, o mod diz "1 metro" ou "menos de 1 metro", em vez de "1 metros" ou "0 metros".
  - No radar, veículo sem nome no jogo é dito pela classe ("Sedã"), como já era na lista do NumPad 4.
  - O bipe do alvo usa a mesma saída de som dos outros tons, com a mesma nota, duração, volume e lado.
- Correção: o NumPad Barra não diz mais "livre" quando o radar não olhou (sem saída de som ou sem varredura recente). Nesse caso ele avisa.
- Correção: o radar confere as sondas de parede a cada frame. Antes o jogo podia descartar a resposta e o radar não achar parede nenhuma.
- Correção: o radar funciona mesmo com o Windows ligado há mais de 25 dias sem reiniciar.
- Correção: o radar volta a avisar de longe quando o assistente de direção está ligado mas não está agindo (de passageiro, em barco, de ré) ou está com os tons desligados.
- Piloto automático de perseguição: com o marcador de alguém dirigindo (como o Lamar na primeira missão), o NumPad asterisco segue o carro dessa pessoa, acerta a velocidade pela dela e diz quem está na frente, se ela está escapando e quando alcança. Preso numa parede, dá ré sozinho. Escolher outro marcador no caminho larga o alvo e vai até ele.
- Estilo do piloto de carro, no menu "Direção": calmo (como antes) ou corrida (130 km/h, não espera sinal e, seguindo alguém, tenta passar na frente).
- Com um marcador escolhido, o piloto de carro entra devagar no marcador em vez de parar a 30 metros. Se não conseguir, diz a que distância e de que lado ele ficou.
- O mod só diz que você chegou num marcador a 4 metros dele, e não mais a 10. Alvo que está dirigindo não conta como chegada.
- Correção: sem waypoint, o piloto usa o marcador que você está seguindo. Antes, perto do destino, ele pedia pra marcar um waypoint.
- Correção: o piloto a pé não para mais longe de um destino que já estava perto.
- Correção: a mira presa não segura mais em inimigo escondido atrás de um carro. Se só a cabeça aparece, mira nela.
- Correção: o leitor de celular lê o aparelho que está na mão, e não mais o da marca do personagem. No prólogo ele pedia ao jogo um celular que não existia ali.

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

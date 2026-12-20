# Ondas 2 e 3: o que testar no jogo

Nada destas ondas foi testado no jogo. Tudo está no menu do mod:
- NumPad 7 e 9 trocam de menu.
- NumPad 1 e 3 andam nos itens.
- NumPad 2 escolhe ou acompanha.
- No controle, segure R3 e aperte R1.

Em todo menu, passar por uma opção deve dizer o valor dela ("Aviso de fogo: ligado. 7 de 9."). No menu "Avisos a pé", isso agora sai "ligado" e "desligado" em vez de "sim" e "não".

## Onda 2

### Voos (menu "Voos", depois do "Piloto")

1. **Rotas fixas** ("De X pra Y"):
   - Peça a pé, longe da pista. Deve vir "Voo de X pra Y", "Indo: X", e no avião "A bordo. Decolando...".
   - Na sequência: "Decolamos...", "Começando o pouso...", "Pousamos em Y.".
   - Teste "Cancelar voo" no chão, a caminho da pista ("Você voltou pra onde estava.") e no ar.
2. **"Quem pilota o avião"**: com "você", cancelar no ar deve dizer "Voo cancelado. Você está no controle.", e o avião tem que obedecer.
3. **Pistas**: o lugar delas é uma estimativa conferida no mapa do jogo.
   - Leia no log a linha escolhida para cada pista e ouça onde o avião para.
   - A McKenzie é a mais duvidosa: ela fica no meio de plantações planas.
4. **"Voar até o waypoint"**:
   - Depois do pouso, com o waypoint a mais de 300 m, o mod cria um carro e liga o piloto automático.
   - Troque o waypoint durante o voo: o carro deve ir para o novo.
5. **"Táxi de helicóptero até o waypoint"**:
   - Peça a pé, na rua.
   - Mude o waypoint no ar. Teste também um waypoint na água, que deve ser recusado.
   - Cancele no ar: o táxi deve pousar perto.
   - Peça de dentro de um prédio: deve recusar.
6. **Regressão**: confira se o resgate do mordomo de helicóptero e o "traga meu veículo" continuam iguais.

### Menu de status

1. **Menu "Navegação"** (depois do "Mundo"), com waypoint e sem ele:
   - destino, distância pela rua, tempo até lá, próxima curva, rua, rumo e altitude;
   - virado para o leste, o rumo deve dizer 90.
2. **Menu "Aeronave"** (depois do "Navegação"):
   - Incline para a direita: deve dizer "pra direita". Suba o nariz: deve dizer "pra cima".
   - "Altura do chão" com o avião parado na pista: "menos de 1 metro".
   - Sobre o mar: "acima da água".
   - Acompanhe a "Altura do chão" num pouso. O ritmo da fala serve?
   - A pé, cada item deve dizer "fora de avião ou helicóptero".
3. **Itens novos em outros menus**:
   - "Jogador" > "Habilidade especial": teste com os três personagens.
   - "Procurado" com as estrelas piscando deve dizer "quase sumindo".
   - "Mundo" > "Quadros por segundo": vai de 5 em 5.

### Comer, beber e fumar (menu próprio, depois do "Extras")

1. **Cardápio**:
   - Os grupos dizem quantos itens têm. NumPad 2 abre o grupo, e "Voltar aos grupos" é o último item.
   - Comida com a vida baixa: "Hambúrguer. Vida: X%."
2. **Álcool**:
   - 1 cerveja: "alegre". 3 cervejas: "bêbado", com andar cambaleante e a câmera balançando.
   - Esperando: "A bebida está passando..." e depois "O efeito da bebida passou."
3. **Cannabis**:
   - Baseado: "relaxado". Bong: "chapado".
   - Confira o efeito de tela. Cigarro: "Sem efeito no jogo."
4. **Animação**:
   - A pé e parado, bebida e fumo tocam uns 8 segundos de animação.
   - Consumir andando não pode deixar o personagem preso.
   - Se o log disser "O jogo não começou o cenário WORLD_HUMAN_SMOKING", o nome da animação do cigarro está errado.
5. **Desfazer**: "Cortar os efeitos", morte, prisão, troca de personagem, missão e F11 desfazem tudo.
6. **Criar veículo**: abra uma categoria e escolha "Voltar às categorias". Deve falar igual a antes.

## Onda 3

### Tumulto (menu "Extras")

1. Passe por "Quem briga", "Intensidade do tumulto" e "Polícia no tumulto": cada um diz o valor.
2. **Tiros**: com "civis e polícia", quando alguém atirar devem tocar dois estalos do lado do tiro, com a fala "Tiros: Policial, 20 metros, à esquerda".
3. **"Polícia no tumulto: prende brigões"**:
   - Deve vir "Polícia chamada...", "A polícia chegou...", "Polícia prendendo um brigão..." e depois "Brigão preso." ou "A polícia desistiu da prisão."
   - Onde a viatura para em relação a você?
4. **Estrela durante o tumulto**:
   - Com polícia no tumulto, deve dizer "Você está procurado: a multidão recuou da polícia."
   - Com "só civis" e polícia "nenhuma", não deve dizer nada.
5. **Menu de pausa**: abra o menu de pausa por mais de 30 s logo depois de começar. Ao fechar, a fase dita e a "Situação do tumulto" devem bater.
6. **Proteção**: com a vida abaixo de 30% perto das brigas, o tumulto deve se desligar e dizer por quê.
7. **Gangues**: com "civis e gangues", aparecem gangues brigando? Podem vir poucas.

### Incêndios florestais (menu "Extras", fora da cidade)

1. Ligue "Incêndios florestais". Uns 30 a 40 s depois deve vir "Incêndio no mato, 250 metros a noroeste."
2. "Incêndio mais perto" diz onde ele está e quantos focos tem.
3. Perto do fogo, o aviso de fogo guia. "Apagar fogo em volta" apaga, e o que apagou não volta.
4. Em uns 4 a 5 minutos, deve dizer "O incêndio no mato apagou." Com o menu de pausa aberto, essa fala só sai ao fechar.
5. Na cidade, não começa nada, e em uns 2 minutos vem o aviso de que não há mato por perto.
6. Morte, missão, desligar a opção ou F11 apagam tudo.

### Vibração do controle (menu "Direção")

1. "Vibração do controle" vem desligada. Ligue e dirija no controle com o assistente Assistivo, rumo a uma parede:
   - toque leve que cresce quando há algo à frente;
   - toques rápidos e separados na hora de frear;
   - tremor longo parado, colado no obstáculo, acelerando.
2. Ela tem que parar ao dar ré, ao sair do carro, ao mexer no teclado, ao abrir o menu de pausa e no F11.
3. Os tons do assistente continuam iguais a antes.

### Explodir veículos (menu "Funções")

1. Na rua deve dizer "4 veículos explodidos." Se tudo estiver perto demais, diz "Nenhum explodido: 2 estão perto demais de você ou dos seus."
2. Nunca explodem: o seu carro, o último que você usou, o reboque ou o carro guinchado, os do mordomo e dos seguranças, e nada a menos de 10 m de você ou da sua equipe.
3. Teste num estacionamento cheio, com um segurança por perto: a explosão em cadeia chega em alguém?
4. Em missão, deve dizer "Agora não dá, você está numa missão."

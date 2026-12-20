# Onda 1: o que testar no jogo

Nada desta onda foi testado no jogo. Todos os itens estão no menu do mod: NumPad 7 e 9 trocam de menu, NumPad 1 e 3 andam nos itens, NumPad 2 escolhe ou liga e desliga. No controle, segure R3 e aperte R1.

## Seguranças e mordomo (menu "Seguranças")

1. **Opções dos guardas:**
   - "Limite de seguranças" vai de 1 a 7. Com "Ficar em missões" ligado, o máximo é 6.
   - "Roupa", "Arma", "Formação" (solta, círculo, linha) e "Colete" (sem, 50%, 100%). A arma e a formação mudam na hora.
   - Confira se a formação volta ao normal depois de "Mandar todos embora".
2. **"Vão até o waypoint":**
   - Funciona com o waypoint a até 300 m.
   - Ao chegar, cada um diz "Segurança 2 chegou ao waypoint."
3. **"Ataquem o alvo":**
   - Mire numa pessoa e escolha o item em até 15 s.
   - Sem ninguém na mira, eles vão no inimigo mais perto que não seja policial.
4. **"Bipe do mordomo":**
   - O bipe vem do lado em que o mordomo está.
   - Dá pra distinguir do radar e do bipe do waypoint?
5. **"Avisar pessoa armada":**
   - Deve falar "Arma à vista: Homem, 12 metros, à direita."
   - Não deve falar do Lamar nem de outros companheiros de missão, nem da polícia quando você tem estrela.
6. **Mordomo de carro:** pedido a pé, perto de rua. Ele chega e você entra sozinho a até 6 m. Com waypoint, ele te leva até lá.
7. **Mordomo de helicóptero** (o que mais precisa de teste):
   - O helicóptero aparece no alto e não cai?
   - Ele deve pousar a pelo menos 15 m de você.
   - A bordo e no ar, "Mandar todos embora" deve ser recusado ("Pouse primeiro").
   - "Parar o serviço do mordomo" no ar deve fazer ele pousar.
   - Saltar do helicóptero em voo: ele deve voltar pra perto de você.
8. **Mordomo de barco:**
   - Peça nadando longe da margem.
   - O bote para do seu lado e você sobe a até 8 m.
   - Teste também sem embarcar, até ele desistir de esperar.

## Avisos a pé (menu "Avisos a pé", todos ligados, menos "Itens")

1. **"Lugares úteis":**
   - Chegue a menos de 40 m de casa, loja de armas, hospital, delegacia ou barbearia.
   - Deve falar algo como "Hospital, 35 metros, à direita." Só repete depois de você se afastar 80 m.
   - Caixa eletrônico e posto ficaram de fora: no modo história eles não aparecem no mapa.
2. **Arma no chão** (ligue "Itens"):
   - Mate alguém armado e chegue perto.
   - Deve falar "Pistola pra pegar, 5 metros, à frente."
3. **"Ladeira":**
   - Ande numa rua íngreme. Deve falar "Subida.", "Descida íngreme." e "Chão plano."
   - Escada também conta: isso incomoda?
4. **"Profundidade":**
   - Mergulhe. Deve falar "2 metros de profundidade." a cada 2 m e "Na superfície." ao subir.
   - Afundar só um pouco não deve falar nada.
5. **"Dano do veículo":**
   - Bata o carro. A lataria, o motor e o tanque são falados ao cair abaixo de 75, 50, 25 e 10%.
   - Entrar num carro já batido não fala nada.
6. **"Polícia por perto":**
   - Com estrela, deve falar "4 policiais por perto. 1 helicóptero da polícia.", no máximo a cada 8 s.
   - Fica repetitivo junto do aviso de inimigos do Combate?

## Combate (menu "Combate")

1. **Trocar a parte do corpo na mira presa:**
   - Ligue "Prender a mira no inimigo", mire segurando o botão direito e puxe o mouse com força.
   - Esquerda sobe pelo corpo (cabeça), direita desce (peito, barriga, pernas), com um bipe.
   - Uma mexida leve troca sem querer? Se trocar, o ajuste é `ForcaDoPuxao` em `PuxaoDaCamera.cs`.
   - No controle, é o analógico direito.
   - A escolha dá a volta: da cabeça, mais um puxão pra esquerda vai pras pernas. Decidir se deve parar nas pontas.
2. **Aviso de cobertura:**
   - Numa luta a pé, perto de muros e carros, deve tocar um bipe duplo do lado da cobertura e falar "Cobertura, 6 metros, à esquerda."
   - Poste e hidrante não devem ser apontados.
   - Ao entrar na cobertura (Q ou RB), os avisos param.
   - "Cobertura mais próxima" no menu repete onde ela está e, no carro, diz "só a pé".

## Piloto (menu "Piloto", depois do "Direção")

1. **"Estilo do piloto de carro":**
   - Calmo, ágil e corrida.
   - No ágil, o NumPad asterisco começa a 70 km/h, desvia de carro parado e para no sinal.
2. **"Evitar rodovias" e "Estradas de terra e estacionamentos":** a rota muda numa viagem longa?
3. **"Estacionar na vaga mais perto":**
   - No banco do motorista, numa rua comum.
   - Deve parar na beira da direita. Se não encostar, diz a quantos metros da beira parou.
   - Na rodovia, recusa.
   - NumPad asterisco cancela.
4. **"Engatar o reboque mais perto":**
   - Num Phantom ou Hauler, com um reboque parado perto.
   - Teste começando atrás e começando na frente do reboque.
   - Num carro comum, deve dizer "Este veículo não puxa reboque."
   - Se todo caminhão disser isso, o nome dos pontos de engate está errado. Olhe as linhas "Engatar:" no log.

## Outros

- Em inglês e espanhol, "à frente" e "atrás" agora saem traduzidos.

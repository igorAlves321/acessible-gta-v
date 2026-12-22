# SDD: assistência do piloto

Aprovado em 22/12/2026. Este arquivo é apagado quando o código for aprovado no jogo e subir: a fonte da verdade é o código.

## Problema

Com o piloto automático ligado, vários avisos falam de coisas que ele já resolve (parede, trânsito, chão, proteção). Eles escondem o que importa: objetivo, inimigos, vida e polícia.

## 1. Calar avisos com o piloto

- Opção "Calar avisos com o piloto", no menu Piloto. Vem ligada. Configuração `Direcao.CalarAvisosComPiloto`.
- Com qualquer piloto ligado, calam: radar, trânsito dirigindo, queda, água, ladeira, cobertura e bipe até o item.
- Nada é falado ao calar nem ao voltar, e a configuração do jogador não muda.
- Aviso que o jogador liga na mão, com o piloto ligado, toca até o piloto desligar. Na próxima vez, volta a calar.
- Nunca calam: legendas, objetivos, inimigos, vida, procurado, dano do veículo e fogo.
- A consulta por tecla (perguntar ao radar) continua respondendo.

## 2. Trânsito dirigindo

- Perde o bipe. Sem o piloto, só fala: "Carro vindo, à esquerda."

## 3. Proteção no tiroteio

- Perde o bipe. Sem o piloto, fala lado e distância: "Proteção à sua frente, 8 metros."
- Ao chegar perto o bastante pra encostar, toca o som de chegada do objetivo e fala o botão: "Proteção. Aperte RB."

## 4. Bipe até o item

- Usa um som que imita o do item no chão do City, diferente do bipe do objetivo, gerado aqui.
- Com o bipe do objetivo tocando, o do item espera calado. O nome do item continua falado.
- Com o piloto, só fala o nome.

## 5. Piloto a pé pega itens

- Pega armas, vida e colete no caminho, inclusive lutando, e depois retoma o destino.
- Até 10 metros sem luta e sem pressa. Com luta ou pressa, até 5 metros e só o que está mais ou menos à frente.
- Com o jogador ferido na luta, a proteção vem antes.
- Ignora vida com a vida cheia, colete com o colete cheio e arma com a munição no máximo.
- Desiste depois de 5 segundos e não tenta de novo o mesmo item.
- Opção "Pegar itens no caminho", no menu Piloto. Vem ligada. Configuração `Direcao.PilotoPegaItens`.

## 6. Opções apelativas

- Menu novo com: Munição infinita, Veículo indestrutível, Jogador invencível e Polícia ignora você.
- Saem dos menus Combate e Funções. Vêm desligadas e o piloto nunca liga nenhuma.
- As configurações continuam nos mesmos lugares do arquivo, pra não perder o que cada um escolheu.

## Fora

- Rádio: só o jogador liga e desliga.

## Pronto quando

- Cada item acima tem um caso no teste do simulador, e os testes antigos continuam iguais.
- Instalado, testado e aprovado no jogo pelo Igor.

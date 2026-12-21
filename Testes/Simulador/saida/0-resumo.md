# Resumo da simulação

Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.

## Prologue (Prólogo)

- **Resultado:** chegou ao fim, em 4.1 min de jogo. Diário: [1-prologue.md](1-prologue.md).
- **Falas do mod:** 98, 49 cortadas por outra fala. **Tiros:** 53, 35 acertos.
  - Cena de abertura: ok, 11 s
  - Mirar nos três reféns: ok, 30 s
  - Detonar a porta do cofre pelo celular: ok, 3 s
  - Entrar no cofre: ok, 28 s
  - Troca pro Trevor e o tiro no segurança: ok, 7 s
  - Se proteger atrás da caixa: ok, 15 s
  - Tiroteio na saída do banco: ok, 22 s
  - Entrar no carro de fuga: ok, 43 s
  - A fuga de carro: ok, 58 s
  - A emboscada final: ok, 18 s
  - Cena final: ok, 4 s

## Franklin and Lamar (a corrida e levar o carro)

- **Resultado:** chegou ao fim, em 4.5 min de jogo. Diário: [2-franklin-and-lamar.md](2-franklin-and-lamar.md).
- **Falas do mod:** 66, 18 cortadas por outra fala. **Tiros:** 0, 0 acertos.
  - Cena de abertura: ok, 8 s
  - Escolher um dos carros: ok, 33 s
  - Seguir o Lamar (a corrida): ok, 58 s
  - Estacionar ao lado do Lamar: ok, 9 s
  - Despistar a polícia: ok, 35 s
  - Levar o carro pra concessionária: ok, 60 s
  - Entrar no carro do Franklin: ok, 28 s
  - Ir pra casa do Franklin: ok, 35 s

## Repossession (a missão seguinte)

- **Resultado:** chegou ao fim, em 6.6 min de jogo. Diário: [3-repossession.md](3-repossession.md).
- **Falas do mod:** 91, 34 cortadas por outra fala. **Tiros:** 31, 24 acertos.
  - Cena de abertura: ok, 8 s
  - Ir até Vespucci: ok, 93 s
  - Procurar a moto nas garagens: ok, 127 s
  - Tiroteio com os Vagos: ok, 23 s
  - Pegar a moto: ok, 45 s
  - Levar a moto pro lava-rápido: ok, 95 s

## O que o mod pediu e o jogo de mentira não imita

Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.

- `Ped.IsSwimmingUnderWater`: 41576x
- `Ped.IsInParachuteFreeFall`: 26782x
- `Ped.IsFalling`: 17199x
- `Ped.IsRagdoll`: 17199x
- `Ped.IsSwimming`: 16122x
- `Ped.ParachuteState`: 15718x
- `Vehicle.IsSubmarine`: 14028x
- `Ped.IsClimbing`: 13845x
- `Ped.IsJumping`: 13836x
- `Ped.IsVaulting`: 13836x
- `Ped.IsSprinting`: 13020x
- `EntityDamageRecordCollection.GetAllDamageRecords`: 12146x
- `Ped.IsJumpingOutOfVehicle`: 3354x
- `Ped.IsGettingUp`: 3354x
- `Ped.IsProne`: 3354x
- `Vehicle.IsAmphibious`: 610x
- `Vehicle.IsSubmarineCar`: 610x
- `Ped.Killer`: 100x
- `Entity.HasBeenDamagedBy`: 59x
- `Entity.DamageRecords`: 29x
- native `IS_FIRST_PERSON_AIM_CAM_ACTIVE`: 27740x
- native `GET_CLOSEST_ROAD`: 1772x

## Erros que o mod gravou no log

Nenhum.

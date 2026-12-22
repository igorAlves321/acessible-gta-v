# Resumo da simulação

Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.

## Prologue (Prólogo)

- **Resultado:** chegou ao fim, em 3,1 min de jogo. Diário: [1-prologue.md](1-prologue.md).
- **Falas do mod:** 97, 33 cortadas por outra fala. **Tiros:** 49, 35 acertos.
  - Cena de abertura: ok, 11 s
  - Mirar nos três reféns: ok, 13 s
  - Detonar a porta do cofre pelo celular: ok, 3 s
  - Entrar no cofre: ok, 21 s
  - Troca pro Trevor e o tiro no segurança: ok, 8 s
  - Se proteger atrás da caixa: ok, 3 s
  - Tiroteio na saída do banco: ok, 19 s
  - Entrar no carro de fuga: ok, 29 s
  - A fuga de carro: ok, 50 s
  - A emboscada final: ok, 18 s
  - Cena final: ok, 4 s

## Franklin and Lamar (a corrida e levar o carro)

- **Resultado:** chegou ao fim, em 4,1 min de jogo. Diário: [2-franklin-and-lamar.md](2-franklin-and-lamar.md).
- **Falas do mod:** 64, 13 cortadas por outra fala. **Tiros:** 0, 0 acertos.
  - Cena de abertura: ok, 8 s
  - Escolher um dos carros: ok, 24 s
  - Seguir o Lamar (a corrida): ok, 57 s
  - Estacionar ao lado do Lamar: ok, 6 s
  - Despistar a polícia: ok, 39 s
  - Levar o carro pra concessionária: ok, 60 s
  - Entrar no carro do Franklin: ok, 21 s
  - Ir pra casa do Franklin: ok, 28 s

## Repossession (a missão seguinte)

- **Resultado:** chegou ao fim, em 4,9 min de jogo. Diário: [3-repossession.md](3-repossession.md).
- **Falas do mod:** 90, 23 cortadas por outra fala. **Tiros:** 34, 24 acertos.
  - Cena de abertura: ok, 8 s
  - Ir até Vespucci: ok, 94 s
  - Procurar a moto nas garagens: ok, 35 s
  - Tiroteio com os Vagos: ok, 26 s
  - Pegar a moto: ok, 26 s
  - Levar a moto pro lava-rápido: ok, 97 s

## O que o mod pediu e o jogo de mentira não imita

Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.

- `Ped.IsSwimmingUnderWater`: 30365x
- `Ped.IsInParachuteFreeFall`: 18388x
- `Vehicle.IsSubmarine`: 13629x
- `Ped.ParachuteState`: 12182x
- `Ped.IsFalling`: 10927x
- `Ped.IsRagdoll`: 10927x
- `Ped.IsSwimming`: 10518x
- `EntityDamageRecordCollection.GetAllDamageRecords`: 9315x
- `Ped.IsClimbing`: 8278x
- `Ped.IsJumping`: 8267x
- `Ped.IsVaulting`: 8267x
- `Ped.IsSprinting`: 7777x
- `Ped.IsJumpingOutOfVehicle`: 2649x
- `Ped.IsGettingUp`: 2649x
- `Ped.IsProne`: 2649x
- `Vehicle.IsAmphibious`: 575x
- `Vehicle.IsSubmarineCar`: 575x
- `Ped.Killer`: 100x
- `Entity.HasBeenDamagedBy`: 59x
- `Entity.DamageRecords`: 29x
- `Ped.MaxHealth`: 11x
- native `IS_FIRST_PERSON_AIM_CAM_ACTIVE`: 22098x
- native `GET_CLOSEST_ROAD`: 1656x

## Erros que o mod gravou no log

Nenhum.

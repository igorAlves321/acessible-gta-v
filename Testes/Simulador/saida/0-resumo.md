# Resumo da simulação

Mod rodando de verdade (o código de GTA/), num GTA de mentira, com um jogador simulado que só decide pelo que o mod fala.

## Prologue (Prólogo)

- **Resultado:** chegou ao fim, em 3,7 min de jogo. Diário: [1-prologue.md](1-prologue.md).
- **Falas do mod:** 100, 41 cortadas por outra fala. **Tiros:** 53, 35 acertos.
  - Cena de abertura: ok, 11 s
  - Mirar nos três reféns: ok, 3 s
  - Detonar a porta do cofre pelo celular: ok, 3 s
  - Entrar no cofre: ok, 29 s
  - Troca pro Trevor e o tiro no segurança: ok, 7 s
  - Se proteger atrás da caixa: ok, 15 s
  - Tiroteio na saída do banco: ok, 22 s
  - Entrar no carro de fuga: ok, 47 s
  - A fuga de carro: ok, 58 s
  - A emboscada final: ok, 18 s
  - Cena final: ok, 4 s

## Franklin and Lamar (a corrida e levar o carro)

- **Resultado:** chegou ao fim, em 4,5 min de jogo. Diário: [2-franklin-and-lamar.md](2-franklin-and-lamar.md).
- **Falas do mod:** 65, 15 cortadas por outra fala. **Tiros:** 0, 0 acertos.
  - Cena de abertura: ok, 8 s
  - Escolher um dos carros: ok, 28 s
  - Seguir o Lamar (a corrida): ok, 58 s
  - Estacionar ao lado do Lamar: ok, 8 s
  - Despistar a polícia: ok, 35 s
  - Levar o carro pra concessionária: ok, 65 s
  - Entrar no carro do Franklin: ok, 28 s
  - Ir pra casa do Franklin: ok, 35 s

## Repossession (a missão seguinte)

- **Resultado:** chegou ao fim, em 6,6 min de jogo. Diário: [3-repossession.md](3-repossession.md).
- **Falas do mod:** 92, 24 cortadas por outra fala. **Tiros:** 31, 24 acertos.
  - Cena de abertura: ok, 8 s
  - Ir até Vespucci: ok, 93 s
  - Procurar a moto nas garagens: ok, 127 s
  - Tiroteio com os Vagos: ok, 23 s
  - Pegar a moto: ok, 45 s
  - Levar a moto pro lava-rápido: ok, 95 s

## O que o mod pediu e o jogo de mentira não imita

Membros da API e natives que o mod chamou e voltaram com um valor padrão (zero, falso, vazio). O que depende deles não foi testado de verdade.

- `Ped.IsSwimmingUnderWater`: 40025x
- `Ped.IsInParachuteFreeFall`: 28171x
- `Ped.ParachuteState`: 20488x
- `Ped.IsFalling`: 16245x
- `Ped.IsRagdoll`: 16245x
- `Ped.IsSwimming`: 15251x
- `Vehicle.IsSubmarine`: 14162x
- `Ped.IsClimbing`: 12977x
- `Ped.IsJumping`: 12968x
- `Ped.IsVaulting`: 12968x
- `Ped.IsSprinting`: 12203x
- `EntityDamageRecordCollection.GetAllDamageRecords`: 11286x
- `Ped.IsJumpingOutOfVehicle`: 3268x
- `Ped.IsGettingUp`: 3268x
- `Ped.IsProne`: 3268x
- `Vehicle.IsAmphibious`: 610x
- `Vehicle.IsSubmarineCar`: 610x
- `Ped.Killer`: 100x
- `Entity.HasBeenDamagedBy`: 59x
- `Entity.DamageRecords`: 29x
- native `IS_FIRST_PERSON_AIM_CAM_ACTIVE`: 27057x
- native `GET_CLOSEST_ROAD`: 1764x

## Erros que o mod gravou no log

Nenhum.

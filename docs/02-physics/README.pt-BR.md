| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Laço do jogo e física

## Passo fixo

O jogo atualiza 60 vezes por segundo com um passo constante de 1/60 s. Com passo constante, os mesmos
comandos produzem sempre o mesmo pulo, então um percurso possível em um computador é possível em todos.

Velocidades que se aproximam de um alvo usam uma exponencial, não uma fração simples:

```csharp
velocity.X += (move * RunSpeed - velocity.X) * (1f - MathF.Exp(-14f * dt));
```

`x += (target - x) * 0.2f` depende de quantos passos cabem em um segundo; esta fórmula, não.

## Um pulo que perdoa

Um pulo completo sai a 620 unidades/s contra uma gravidade de 1600 unidades/s². Ele sobe
620² / (2 · 1600) = 120 unidades e dura 2 · 620 / 1600 = 0,775 s. A 270 unidades/s, isso cobre cerca
de 209 unidades.

Pessoas não apertam botões com essa precisão, então há quatro gentilezas:

| Gentileza | Valor | Perdoa |
|---|---|---|
| Coyote time | 0,10 s | Pular logo depois da borda |
| Buffer de pulo | 0,12 s | Apertar logo antes de pousar |
| Folga na borda | 10 unidades | Ficar com meio pé para fora |
| Altura variável | corte para 45% | Um toque curto dá um pulinho |

Ninguém percebe que elas existem. Todo mundo percebe quando faltam.

## Pouso: comparar antes e depois

As plataformas são de "mão única": só param pés que vêm de cima. O teste não pergunta "o pé está
dentro da plataforma?". Ele pergunta "o pé estava acima antes do passo e está abaixo agora?".

Na velocidade terminal de 800 unidades/s, um passo cobre 13 unidades. Uma plataforma fina poderia
escapar da primeira pergunta, mas nunca da segunda. A plataforma também usa a própria posição antes e
depois do passo, porque pode ter se movido.

Um atleta em pé sobre algo que se move recebe o mesmo deslocamento. Sem isso, a balsa deslizaria por
baixo dos pés.

## Perigos como funções do tempo

Plataformas móveis, pedras e vento não guardam estado. A posição deles é uma fórmula:

```csharp
public Vector2 LeftAt(float time) => Rest + Travel * MathF.Sin(MathF.Tau * time / Period + Phase);
```

Três coisas vêm de graça: nenhum erro acumulado, nada para reiniciar depois de uma queda e qualquer um
pode perguntar sobre o futuro. A CPU usa isso para checar se a balsa estará lá quando ela pousar.

## Um percurso sempre possível

`CourseGenerator` encadeia ligações do início ao último local: um pulo, uma escalada ou uma corda sobre
um vão largo. Cada pulo é uma fração do alcance calculado acima (`GapFactor`), então um vão impossível
não pode ser gerado. Os primeiros vãos são até 25% mais suaves que os últimos.

Pedras exigem mais cuidado. Depois que uma pedra passa, precisa haver tempo para chegar ao topo antes
da próxima:

```
período >= tempo para a pedra passar pelo corpo + tempo de escalada + 1 s de folga
```

Para uma parede de 300 unidades: 370 / 380 + 300 / 150 + 1 = 3,97 s. A primeira versão usava 3 s fixos
na chuva de pedras. A CPU ficava presa ao pé das paredes, e tinha razão: ninguém conseguiria subir.
`FairRockPeriod` agora garante a janela, e um teste prova isso.

![Uma pedra cai na direção de um atleta que começou tarde demais](../media/images/rocky-falling-rock.png)

## Plataformas que cedem

Algumas plataformas têm bordas laranja. Elas racham no primeiro toque, caem depois de 1,2 s e voltam 3,4 s depois da
rachadura. A mais larga leva 220 / 270 = 0,8 s para atravessar, então há tempo para correr, mas não para pensar duas vezes.

![Os pedaços de uma plataforma frágil caem; uma linha tracejada marca onde ela voltará](../media/images/water-fragile-platform.png)

O perigo precisa ser justo, então o gerador segue três regras:

- o que vem depois de uma plataforma frágil é parado, sólido e está a um pulo simples: nunca uma balsa para esperar ou uma
  parede para escalar;
- os locais de passar roupa e os fins de escalada nunca quebram;
- depois de uma queda, o atleta volta à última plataforma **sólida**.

A Floresta não tem nenhuma, porque a primeira prova ensina o básico.

## A queda

Uma queda terminava 380 unidades abaixo da última plataforma, na hora. Era prático e inofensivo. Agora, nessa profundidade,
a queda não tem mais salvação, mas continua até 720 unidades: a câmera mergulha, a luz vai embora e só então o atleta volta.
Custa cerca de meio segundo a mais, e a penalidade é a mesma, 3 s. O abismo parece mais fundo porque o jogador o vê.

O vento também cresce com a altura, até 50% a mais a 1200 unidades acima do início.

## Fôlego

Escalar gasta fôlego, ficar parado gasta metade e o chão devolve. Na Rocha, os braços duram 3,6 s e a
parede mais alta leva 340 / 150 = 2,3 s. A margem permite uma pausa, não duas.

## A tábua: um pêndulo invertido

Equilibrar uma vassoura no dedo é um pêndulo invertido: quanto mais ela inclina, mais rápido cai.

```csharp
TiltSpeed += (Tilt * FallAcceleration + shake + push * PushAcceleration) * dt;
TiltSpeed *= MathF.Exp(-Damping * dt);
Tilt += TiltSpeed * dt;
```

A trepidação é a soma de dois senos de frequências sem relação: parece aleatória e é repetível. A tábua
fica pronta depois de 3 s nivelada. A parte do tempo em que ficou nivelada vira a **estabilidade**, que
absorve até 60% do balanço durante a passadoria. Uma montagem cuidadosa compensa depois.

## A roupa: uma grade

Simular tecido seria um projeto à parte. A roupa é uma grade de 16 x 10 células, e cada uma tem
amassado, calor e uma marca de "queimada". A cada passo, as células sob o ferro (uma elipse):

- perdem amassado, 1,8 vez mais rápido com vapor;
- param em 55% se forem teimosas e não houver vapor;
- ganham calor e queimam para sempre em 1.

As outras esfriam. Uma camiseta esquenta a 0,7 por segundo: o ferro pode ficar parado por cerca de
1,4 s. Em velocidade máxima, o ferro atravessa uma célula em cerca de um quarto de segundo, então
deslizar é seguro. Toda a estratégia sai dessas poucas linhas.

De vez em quando, um **solavanco** é anunciado com 0,9 s de antecedência. O ferro levantado ganha
pontos de estilo; o encostado escorrega e amassa o tecido. Um aviso seguido de uma decisão é justo; uma
surpresa é só azar.

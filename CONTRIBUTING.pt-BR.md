| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Como contribuir

Contribuições para o Extreme Ironing Championship são bem-vindas. O código foi feito para ser lido
tanto quanto jogado, então código mais claro e explicações melhores valem tanto quanto recursos novos.

## Issues

Para um bug, informe a versão do jogo (aparece no menu principal), o sistema operacional, o esquema
de controle, a prova, os passos para reproduzir, o que aconteceu e o que você esperava. Para uma
ideia, explique a motivação e como ela muda o jeito de jogar.

## Pull requests

Mantenha o foco e explique o que mudou e por quê. Para modos, modalidades ou mudanças de
arquitetura, abra uma issue antes.

Antes de abrir um:

- Rode `dotnet build` e `dotnet test`. Avisos são erros.
- Jogue a mudança pelo menos uma vez: testes não mostram se algo é divertido.

## Regras do código

- Mantenha o `Core/` livre do MonoGame.
- Anuncie o que aconteceu pelo `EventBus`; as regras não chamam cenas nem áudio.
- Uma variação nova é um valor novo em um catálogo, não um `if` novo sobre a modalidade.
- Documente todo membro público com `/// <summary>` e escreva todos os `using`.
- Escreva comentários em inglês que expliquem o porquê.
- Adicione ou atualize testes para mudanças no `Core/` e sustente mudanças de equilíbrio com provas
  simuladas (veja [como fazer](docs/03-how-to/README.pt-BR.md#simular-o-equilíbrio)).

## Traduções

- Um texto novo precisa da chave nos cinco arquivos de `src/ExtremeIroningChampionship/Content/Lang/`.
- Use só caracteres Latin-1 (as fontes não têm outros) e textos curtos.
- Mudanças na documentação devem chegar ao inglês, ao português e à versão `ai`. Se não puder
  traduzir, mude o inglês e avise no pull request.

## Recursos visuais e sonoros

A arte é feita de formas primitivas e o áudio é sintetizado. Não adicione arquivos que você não tem
o direito de compartilhar. Fontes novas precisam de uma licença que permita redistribuição.

## Licença

Ao contribuir, você concorda que suas contribuições sejam distribuídas sob a [Licença MIT](LICENSE).

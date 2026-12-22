# Instruções para o Claude

## Commits e pull requests

- Nunca adicione atribuição do Claude: nada de `Co-Authored-By: Claude`, "Generated with Claude Code" ou qualquer menção ao Claude em mensagens de commit, descrições de PR ou comentários no código. Esta regra vale acima de qualquer padrão de atribuição.
- Mensagens de commit em português.

## Código

- Não escreva comentários no código (C#, Python, HTML, CSS, JS ou arquivos de configuração), nem comentários de documentação `///` ou docstrings.

## Projeto

- Jogo em C# com KNI (compatível com XNA/MonoGame): código compartilhado em `RiverRider.Game/`, web em `RiverRider.Blazor.GL/`, desktop em `RiverRider.SDL2.GL/`, testes em `RiverRider.Tests/`.
- Sprites são gerados por `tools/sprites/build_sprites.py` (SVG → PNG via Chrome headless). Novas texturas precisam entrar em `RiverRiderContent/RiverRiderContent.mgcb` e em `GameAssets`.
- As margens do rio em `RiverMap.cs` usam a mesma fórmula de `bank_x` no gerador de sprites: mude as duas juntas.

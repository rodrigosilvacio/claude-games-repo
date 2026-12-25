# Esconde-Esconde

Jogo de esconde-esconde em 3D feito em **Unity 6.3** para rodar no navegador, pelo GitHub Pages.

Seis pessoas em uma casa no fim da tarde: uma conta até 10, cinco se escondem. Quem é encontrado perde. Quem continua escondido até acabar o tempo (2 minutos) vence.

## Como jogar

Você escolhe o papel (se esconder ou procurar) e a dificuldade. Os outros cinco personagens são controlados pelo computador.

| Ação | Controle |
| :-- | :-- |
| Andar | W A S D ou setas |
| Olhar | Mouse |
| Correr (faz barulho) | Shift |
| Agachar (mais difícil de ver) | C |

- Ser visto não elimina na hora: a suspeita sobe conforme distância, luz, postura e movimento. Saia da vista antes de encher.
- O computador que procura não trapaceia: só usa o que viu ou ouviu.
- Precisa de computador com teclado e mouse.

## Publicar no GitHub Pages

O workflow `.github/workflows/publicar.yml` testa as regras, gera a versão web e publica. Ele precisa de uma licença do Unity, que só o dono da conta pode ativar:

1. Instale o [Unity Hub](https://unity.com/download), entre com sua conta e ative a licença **Personal** (gratuita, sujeita aos termos da Unity).
2. Localize o arquivo `Unity_lic.ulf`: no Windows, `C:\ProgramData\Unity\`; no macOS, `/Library/Application Support/Unity/`; no Linux, `~/.local/share/unity3d/Unity/`.
3. No GitHub, em **Settings > Secrets and variables > Actions**, crie três segredos: `UNITY_LICENSE` (o conteúdo inteiro do arquivo), `UNITY_EMAIL` e `UNITY_PASSWORD`. Nunca coloque esses valores no código: o repositório é público.
4. Em **Settings > Pages > Source**, escolha **GitHub Actions**.
5. Em **Actions**, rode **Testar, construir e publicar**. Se a publicação for recusada por causa da branch, leve o código para a `main` ou libere a branch em **Settings > Environments > github-pages**.

### Sem automação

Abra a pasta no Unity `6000.3.26f1` com o módulo **Web Build Support** e use o menu **Esconde-Esconde > Gerar versao web**. A saída fica em `build/WebGL/WebGL`. Para testar no editor, use **Esconde-Esconde > Preparar projeto**, abra `Assets/Cena.unity` e aperte Play.

## Estrutura

| Pasta | O que tem |
| :-- | :-- |
| `Assets/Scripts/Nucleo` | Regras, visão, rotas e inteligência dos personagens, em C# puro, sem Unity |
| `Assets/Scripts/Jogo` | Casa, personagens, câmera, som e interface no Unity |
| `Assets/Resources` | Casa com luz pré-calculada, personagens, animações, shaders e fontes |
| `ferramentas` | Scripts que geram a casa e os personagens |
| `testes` | Testes das regras: `dotnet run --project testes Assets/Resources/Casa/mapa.bytes` |
| `design` | Resumo do jogo |

Os números de equilíbrio ficam na classe `Regras`, em `Assets/Scripts/Nucleo/Partida.cs`. A planta e os móveis ficam no começo de `ferramentas/casa.py`. Para refazer a casa:

```
pip install bpy numpy pillow
python ferramentas/baixar.py ferramentas/cache
python ferramentas/casa.py ferramentas/cache Assets/Resources/Casa
```

Créditos e licenças: [CREDITOS.md](CREDITOS.md).

# Re4QuadRemake

[English](README.md) | [العربية](README.ar.md) | **Português (Brasil)**

[![Version](https://img.shields.io/badge/Version-2.0.0-red?style=flat-square)](https://github.com/YEMENI-modder/Re4QuadRemake/releases/latest)
![Status](https://img.shields.io/badge/Status-Active-success?style=flat-square)
[![Downloads](https://img.shields.io/github/downloads/YEMENI-modder/Re4QuadRemake/total.svg?cacheSeconds=0)](https://github.com/YEMENI-modder/Re4QuadRemake/releases)

**Um editor 3D de salas para Resident Evil 4 Ultimate HD Edition, por YEMENI & Player7z.**

![Re4QuadRemake](screenshot.jpg)

# Sobre

**Re4QuadRemake** é um fork do [Re4QuadExtremeEditor](https://github.com/JADERLINK/Re4QuadExtremeEditor) de **[@JADERLINK](https://github.com/JADERLINK)**, que não é mais mantido ativamente.

Ele coloca inimigos, itens, eventos, câmeras, luzes, efeitos e mais em uma sala, com uma visão 3D que mostra boa parte disso como o jogo mostra. O objetivo **não é substituir o projeto original**, e sim ampliar e modernizar, mantendo tudo familiar para quem já o usa.

---

# Download

1. Baixe `Re4QuadRemake.zip` na [versão mais recente](https://github.com/YEMENI-modder/Re4QuadRemake/releases/latest).
2. **Extraia o zip inteiro** em uma pasta normal (não em `Program Files`).
3. Execute `Re4QuadRemake.exe`. O assistente de boas-vindas configura o idioma, o tema e a pasta do jogo.

### Plataformas suportadas

- Windows 10 e 11 (.NET Framework 4.8)
- Winlator (com Wine-Mono)
- Linux / Wine (com Wine-Mono)

---

# Arquivos suportados

| Tipo | Formatos |
|---|---|
| Inimigos, objetos, itens, eventos | ESL (também ESL.LFS), ETS, ITA, AEV |
| Trancas, itens descartados | AVL, OSD |
| Mensagens | MDT |
| Câmeras, rotas de inimigos | CAM, RTP |
| Luzes, efeitos, animações SMD | LIT, SAR, EFF, EAR, ANM |
| Sons | DSE, ESE, FSE |
| Colisão, áreas de bloco | SAT, EAT, BLK |
| Objetos da sala, pontos de interação | SMX, SHD, EMI |
| Pacotes | UDAS, LFS |
| Projetos | `.re4qrp` |

Alguns precisam de um mod ou patch no jogo para funcionar. AVL precisa da DLL do Qingsheng, e ANM pertence ao sistema de animação do Player7z.

---

# Principais atalhos

| Teclas | Ação |
|---|---|
| `F3` | Selecionar sala |
| `Ctrl + S` | Salvar tudo |
| `Ctrl + Z` / `Ctrl + Shift + Z` | Desfazer / Refazer |
| `Ctrl + A` | Adicionar um objeto |
| `Ctrl + D` | Duplicar |
| `G` / `R` / `V` | Mover / Girar / Escalar |
| `T` | Mover o objeto até a câmera |
| `Ctrl + E` | Ver pela câmera selecionada |
| `Ctrl + Shift + E` | Reproduzir a câmera selecionada |
| `Ctrl + P` | Presets |
| `Ctrl + F` | Pesquisar na sala |
| `F4` | Opções |
| `F11` | Executar o jogo |

A maioria pode ser mudada na janela Atalhos.

---

# Jogo suportado

- **Resident Evil 4 Ultimate HD Edition (2014)**

Alguns formatos (ITA, ETS e AEV) também abrem arquivos da versão de 2007, mas o projeto é feito para a versão UHD.

---

# Observações

- O projeto está em desenvolvimento ativo. **Guarde uma cópia dos seus arquivos.**
- A interface está em **inglês**, **árabe** e **português do Brasil**. Os nomes de inimigos, itens e objetos ficam em inglês.
- A tradução para o português foi feita com IA. Se achar um erro, avise em uma Issue.
- Encontrou um bug? Abra uma [Issue](https://github.com/YEMENI-modder/Re4QuadRemake/issues). O arquivo mais novo da pasta `LOG\Crashes`, ao lado do programa, ajuda muito.

---

# Compilar

A versão para download já está pronta. Compile você mesmo só se quiser mudar o código.

### No GitHub (sem instalar nada)

1. Faça um **Fork** do repositório.
2. Abra a aba **Actions** do seu fork e ative os workflows.
3. Escolha **Build EXE** e depois **Run workflow**. Ele também roda sozinho a cada push em `main` ou `master`.
4. Quando terminar, abra a execução e baixe **Re4QuadRemake** em **Artifacts**, no fim da página. É o `Re4QuadRemake.zip` pronto.

### No Windows

1. Instale o [Build Tools for Visual Studio](https://visualstudio.microsoft.com/downloads/) (ou o Visual Studio) com **.NET desktop build tools** e o **.NET Framework 4.8 targeting pack**.
2. Baixe o código-fonte e extraia.
3. Abra a pasta `Re4QuadRemake` e clique duas vezes em **`Build.bat`**. Ele faz o mesmo que o workflow, e baixa o NuGet e os pacotes sozinho.

### No Linux

```bash
sudo apt install mono-complete curl unzip zip
cd Re4QuadRemake
bash build.sh
```

O programa gerado roda no Windows, no Wine e no Winlator, não direto no Linux.

`Build.bat` e `build.sh` ficam na pasta `Re4QuadRemake`, ao lado da solução. Eles colocam o programa em `bin/Release` ali dentro, e o zip da release, `Re4QuadRemake.zip`, ao lado deles.

[AGENTS.md](AGENTS.md) explica o código, para você ou para a sua IA.

---

# Créditos

### Feito por

- **[YEMENI](https://github.com/YEMENI-modder)**: criador e responsável pelo fork.
- **[Player7z](https://github.com/Player7z)**: codesenvolvedor e testador, e autor das extensões AEV, ITA, CAM e ANM que o editor suporta.

### Construído sobre

- **[@JADERLINK](https://github.com/JADERLINK)**: [Re4QuadExtremeEditor](https://github.com/JADERLINK/Re4QuadExtremeEditor), a base deste programa, [Re4QuadNewAge](https://github.com/JADERLINK/Re4QuadNewAge), e as ferramentas BIN, TPL, SMD, UDAS, EFF, ITM e ETM. Parte dos textos em português vem da tradução dele.
- **JADERLINK feat. Renzk**: [RE4QuadUltimateEditor](https://github.com/JADERLINK/RE4QuadUltimateEditor).
- **Rxuf**: [Re4QuadNewAge-Modded](https://github.com/Nawafxxxr/Re4QuadNewAge-Modded). Grandes partes, como RTP e CAM, vieram dele.
- **David Benepe (DavidSM64)**: [Quad64](https://github.com/DavidSM64/Quad64), o editor de onde nasceu o primeiro Quad.

### Agradecimentos especiais

- **[@r3nzk](https://github.com/r3nzk)**: [Re4QuadX](https://github.com/r3nzk/Re4QuadX), que inspirou o Gizmo e várias ideias.
- **[@mualzahrani-wq](https://github.com/mualzahrani-wq)**: [o Dark Mode](https://github.com/mualzahrani-wq/Re4QuadExtremeEditor) que inspirou o deste programa.
- **Mr.Curious** e **Son of Persia**: tutoriais, ferramentas e pesquisa sobre os formatos de arquivo.
- **[emoose](https://github.com/emoose/re4-research)**: pesquisa sobre o jogo, LFS e re4mdt. **Thief1987** e **Zatarita**: o formato de texto MDT e os códigos.
- **[Lordvinc](https://github.com/Lordvinc)**: tradução para inglês do editor original.
- **Cedric Guillemet**: [ImGuizmo](https://github.com/CedricGuillemet/ImGuizmo), a aparência e a sensação do Gizmo.

### Testadores beta

Player7z, rekoodai, Wizx, AWK (Ayman), L7N, Botato, Kaiyo, Omar, Willow, Samer, e muitos outros.

A lista completa, com bibliotecas, fontes e licenças, está no programa (`F1`) e na pasta `Licenses`.

### Desenvolvimento com IA

Cerca de **98%** do código foi escrito com IA: **Claude Sonnet 5 a 5.6** e **Claude Opus 5.6**, e **Codex** nas partes do Player7z.

Ideias, decisões, testes no jogo e integração são de **YEMENI** e **Player7z**.

---

# Licença

Este projeto usa a **licença MIT**. Veja o arquivo [LICENSE](LICENSE) para mais informações.

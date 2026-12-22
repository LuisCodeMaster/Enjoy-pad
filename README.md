# Enjoy Pad

Software de configuração não oficial para o controle **GameSir Nova Lite 2** no Windows.

Como a GameSir não disponibiliza um aplicativo oficial de configuração para esse modelo, o Enjoy Pad lê o controle físico, aplica os ajustes que você configurar e entrega a saída para o Windows através de um controle Xbox 360 virtual — funcionando em qualquer jogo que já suporte controle, sem precisar de suporte nativo do jogo ao GameSir.

## Funcionalidades

- **Remapeamento de botões** — troque o que cada botão físico faz.
- **Combos (macros)** — um botão aciona uma sequência de outros automaticamente.
- **Ajuste de manches e gatilhos** — zona morta, curva de resposta e inversão de eixos.
- **Modos prontos** — pontos de partida de sensibilidade para Luta, Corrida, Tiro (FPS) e Plataforma.
- **Controle de vibração** — aumente, diminua ou teste a intensidade da vibração.
- **Painel "Ao vivo"** — veja em tempo real os manches, gatilhos, direcional e botões reagindo aos seus ajustes.
- **Perfis** — salve e troque entre configurações diferentes.
- **Reconexão automática** — detecta quando o controle cai e volta sozinho.
- **Cor de destaque personalizável** — escolha a cor do tema do programa.
- **Bandeja do sistema** — fica em segundo plano sem ocupar a barra de tarefas.

## Requisitos

- Windows 10/11 (x64)
- [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases) instalado (driver de controle virtual; não vem embutido pois é um driver de kernel)

## Como usar

1. Instale o driver ViGEmBus.
2. Baixe/compile o `Enjoy Pad.exe`.
3. Abra o programa, ajuste os controles e clique em **Ativar configuração**.

> Na primeira execução em uma máquina nova, o Windows SmartScreen pode avisar que o app é de um editor desconhecido (não é assinado digitalmente). Clique em "Mais informações" → "Executar assim mesmo".

## Compilando do código-fonte

Requer [.NET SDK](https://dotnet.microsoft.com/download) (net10.0-windows).

```powershell
dotnet build InputSoftware.slnx

# Executável único (self-contained)
dotnet publish src\InputSoftware.App\InputSoftware.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## Tecnologias

- C# / WPF (.NET)
- [ViGEmBus](https://github.com/nefarius/ViGEmBus) + [Nefarius.ViGEm.Client](https://github.com/nefarius/ViGEm.NET) para o controle virtual
- XInput para leitura do controle físico

## Aviso

Este é um projeto não oficial, sem vínculo com a GameSir. Feito a partir de engenharia reversa de APIs públicas do Windows (XInput/HID), sem uso de nenhum software ou protocolo proprietário da GameSir.

## Licença

[MIT](LICENSE)

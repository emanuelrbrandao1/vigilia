# Vigília

[![Testes no Windows](https://github.com/emanuelrbrandao1/vigilia/actions/workflows/tests.yml/badge.svg)](https://github.com/emanuelrbrandao1/vigilia/actions/workflows/tests.yml)

O Vigília cria uma barreira inicial mínima às distrações digitais: uma pequena pausa entre o impulso de abrir um site e a decisão de acessá-lo. O objetivo é aumentar a produtividade e o rendimento, além de ter mais tempo disponível para a vida real.

O projeto surgiu da inspiração em aplicações como o Cold Turkey e em extensões de bloqueio de sites. Ao explorar essas ferramentas, percebi algumas limitações em relação ao que buscava para minha rotina e decidi desenvolver uma solução personalizada, com regras e recursos que atendessem às minhas necessidades.

Você define os horários, as cotas de uso e os períodos de foco que fazem sentido para sua rotina em um painel no Windows. A extensão aplica os limites no Chrome e no Edge, contando o tempo na aba ativa com o navegador em primeiro plano.

![Demonstração: a cota do site acaba, a página de bloqueio aparece, o pedido de mais tempo espera 24 horas e a redução vale na hora](docs/demo.gif)

A demonstração usa telas do programa com dados fictícios. O projeto está em fase de protótipo e a instalação é manual.

Para avaliar a implementação, consulte as [decisões técnicas e a revisão de funcionamento](docs/engenharia.md). O serviço que altera o hosts é opcional e ainda tem [limitações de segurança conhecidas](SECURITY.md).

## O que ele faz

![Painel do Vigília com regras e histórico fictícios](docs/painel-demo.png)

- Bloqueio permanente, horários de bloqueio e cotas de minutos por dia ou por faixa.
- Sessões de estudo com duração escolhida pelo usuário.
- Restrições temporárias de um site (1 dia, 3 dias, 1 semana ou outro prazo), que terminam sozinhas.
- Grupos prontos de sites (Redes sociais, Vídeos curtos, Streaming e Vídeos) para criar uma regra mais rápido.
- Limite só para uma parte de um site, como `youtube.com/shorts` ou `instagram.com/reels`, sem limitar o resto.
- Cota compartilhada entre Chrome e Edge.
- Várias regras para o mesmo domínio: por exemplo, 20 minutos na faixa escolhida e no máximo 40 minutos no dia inteiro. Todas precisam permitir o acesso.
- Arquivamento de regras sem perder a configuração.
- Espera de 24 horas para mudanças que liberam mais acesso. Restrições adicionais entram em vigor imediatamente.
- Pausa temporária em bloqueios permanentes: 30 minutos de espera, 10 minutos de acesso e intervalo de 24 horas por site/grupo, contado desde o início previsto da liberação anterior.
- Histórico de 14 dias: verde sem uso registrado, cinza dentro da pausa permitida e vermelho fora da regra. Uso no celular pode ser registrado manualmente.

O painel inclui uma reflexão opcional antes de pedir uma pausa. A conversa no ChatGPT é aberta somente por iniciativa do usuário, com texto copiado para colar manualmente. Não há API de IA nem envio automático. A conversa não autoriza desbloqueios.

## Como funciona

```mermaid
flowchart LR
    P[Painel Windows Forms] <--> D[(Dados locais)]
    C[Extensão Chrome] <--> H[Conector Native Messaging]
    E[Extensão Edge] <--> H
    H <--> D
    P --> G[Serviço opcional do Windows]
    G --> A[Bloco próprio no arquivo hosts]
```

O painel e o conector são escritos em C# com .NET Framework 4.8. A extensão usa JavaScript e Manifest V3. PowerShell cuida da instalação, dos atalhos e do bloqueio permanente no Windows.

A lista de bloqueios do Windows é independente das cotas da extensão. Um site presente nas duas listas continua bloqueado pelo Windows mesmo com minutos disponíveis. O serviço opcional coordena a retirada e a restauração das entradas durante uma pausa solicitada.

## Decisões técnicas

- **Restringir vale na hora, liberar espera 24 horas.** Para saber se uma edição libera acesso, o motor compara o que a regra antiga e a nova permitem em cada minuto da semana, e não os campos do formulário. Mudar o modo da regra passa pela mesma comparação ([`Changes.cs`](painel/Changes.cs)).
- **A contagem fica no conector, não na extensão.** Assim, Chrome e Edge gastam a mesma cota, e ela continua valendo com o painel fechado.
- **Na falha, a extensão bloqueia.** Isso já teve um custo: uma regra com caminho passou do limite de memória do Chrome, que recusa a atualização inteira, e os outros sites com regra também foram bloqueados. A correção trocou uma expressão regular ([`35ea24d`](https://github.com/emanuelrbrandao1/vigilia/commit/35ea24d)).

Mais detalhes em [decisões técnicas e revisão de funcionamento](docs/engenharia.md).

## Instalar pelo código

Requisitos: Windows 10/11 com .NET Framework 4.8, Windows PowerShell 5.1, Node.js 22 ou superior e Chrome ou Edge compatível com extensões Manifest V3. A compilação usa o compilador do .NET Framework instalado no Windows.

1. Clone o projeto e compile. Isso gera os executáveis, ícones e o manifesto do conector para a pasta atual, sem instalar o serviço ou alterar o arquivo hosts.

   ```powershell
   git clone https://github.com/emanuelrbrandao1/vigilia.git
   cd vigilia
   powershell -NoProfile -ExecutionPolicy Bypass -File .\painel\Compilar.ps1
   ```

2. Registre o conector e crie os atalhos para seu usuário:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\painel\Instalar.ps1
   ```

3. Abra `chrome://extensions` ou `edge://extensions`, ative o modo do desenvolvedor e escolha **Carregar sem compactação / Carregar descompactado**. Selecione a pasta `painel/extensao`.
4. Repita a instalação nos navegadores e perfis que você usa. Para aplicar limites em janelas privadas, habilite a permissão de execução em anônimo/InPrivate nos detalhes da extensão.
5. Abra o atalho **Foco local**, que exibe o painel Vigília. Confira a conexão e crie suas regras. A primeira instalação começa sem regras pessoais.

Não mova a pasta depois de registrar o conector. Se precisar movê-la, compile e registre novamente no novo local. A instalação registra um único conector `br.local.foco` por usuário, então instalar outra cópia substitui o caminho registrado.

Para o bloqueio permanente pelo Windows, use o atalho **Bloqueio permanente**. Aplicar entradas no hosts pede autorização de administrador. Para as pausas integradas, o botão **Ativar serviço do Windows** instala o serviço `FocoLocalGuard`, também com autorização de administrador. Não é necessário instalá-lo para usar cotas comuns pela extensão.

Consulte [o guia de uso e dados locais](docs/uso.md) antes de configurar as pausas do Windows.

## Testes

```powershell
# Compila versões de teste sem substituir executáveis em uso e executa os testes C#.
powershell -NoProfile -ExecutionPolicy Bypass -File .\painel\Compilar.ps1 -PrepararAtualizacao

# Testes da extensão, sem um navegador real.
node --experimental-vm-modules --test .\painel\test-extension.mjs

# Conectores em pastas temporárias com dados fictícios.
$env:FOCO_TEST_STAGED = '1'
node .\painel\test-native.cjs
node .\painel\test-pending-native.cjs

# Motor de hosts em arquivos temporários e espera de 24 horas.
powershell -NoProfile -ExecutionPolicy Bypass -File .\Testar.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\Testar-Mudancas.ps1
```

O motor possui 273 verificações, incluindo restrições temporárias, regras combinadas para o mesmo domínio, faixas que cruzam a meia-noite, consumo compartilhado, alterações pendentes, recuperação de pausas e migração do histórico. A extensão tem 13 cenários automatizados, incluindo erro transitório ao iniciar e perda de comunicação na página de bloqueio. Os prazos longos são testados com relógio simulado. Os testes de hosts não alteram o arquivo hosts real.

Há também um teste opcional com navegador real. Instale o Playwright (`npm install --no-save --package-lock=false playwright`) e execute `node painel/test-browser.cjs`. Ele exige Chrome ou Edge instalado e o conector já registrado. Usa um perfil temporário, mas comunica-se com a instalação registrada e atualiza seu estado de conexão. Não é um teste isolado de dados pessoais. Aceita uma instalação sem regras, verificando a conexão e a correspondência entre regras recebidas e aplicadas. Use `FOCO_TEST_BROWSER=chrome` para Chrome, ou deixe sem essa variável para Edge.

Para conferir a página de bloqueio no Chrome, defina `FOCO_TEST_BLOCKED_URL` com um endereço já bloqueado na instalação registrada e execute `node painel/test-blocked-browser.cjs`. Ele abre um perfil temporário, confirma o encaminhamento à página do Vigília e verifica que o botão de reabrir continua oculto. Não altera regras nem instala a extensão no perfil pessoal.

## Limites e privacidade

O Vigília é uma ferramenta de autocontrole. Quem controla o computador pode desativar a extensão, usar outro perfil, editar arquivos ou mudar o relógio. Ele não oferece proteção inviolável nem filtragem automática de todo conteúdo adulto.

A contagem pausa após 60 segundos sem interação de teclado ou mouse, inclusive durante leitura e vídeos. O histórico verde significa ausência de uso registrado, não comprovação de que nenhum outro dispositivo foi usado.

Os dados ficam na pasta da instalação. A extensão identifica o endereço da aba ativa e salva totais dos sites configurados, sem histórico completo de navegação ou leitura do conteúdo das páginas. Se a pasta estiver em um serviço de sincronização, os dados podem ser sincronizados por esse serviço.

Este repositório contém código e material de demonstração. Não inclui dados de uso, backups do hosts, configuração pessoal de DNS ou credenciais. Não há instalador assinado ou extensão publicada nas lojas nesta versão.

## Licença

Distribuído sob a [licença MIT](LICENSE).

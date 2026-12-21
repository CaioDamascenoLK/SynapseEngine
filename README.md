# Synapse Studio 3.0 · Windows x64

Editor e player próprios em C# e WPF. A interface desktop não depende de HTML, navegador, WebView, Tauri ou Node.js. Use Windows 10/11 x64 com .NET Framework 4.8. Node.js e Python são opcionais para os painéis que os usam.

**Segurança** — O Defender sinalizou Synapse.exe da 0.1.0. Não restaure nem execute aquela versão. A 3.0 usa um projeto WPF separado, sem o lançador antigo. Os binários não têm assinatura comercial. Mantenha a proteção ativa.

## Instalação

[Portátil Windows](https://github.com/CaioDamascenoLK/SynapseEngine/actions/runs/50751374195/artifacts/17415224750) · [Instalador](https://github.com/CaioDamascenoLK/SynapseEngine/actions/runs/50751374195/artifacts/17415124989) · [Build de referência e artefatos](https://github.com/CaioDamascenoLK/SynapseEngine/actions/runs/50751374195) · [Compilações mais recentes](https://github.com/CaioDamascenoLK/SynapseEngine/actions/workflows/native.yml)

No GitHub Actions, entre na sua conta para baixar os artefatos. Eles expiram. No portátil, extraia a pasta inteira e abra **SynapseStudio.exe**. Mantenha os componentes da pasta juntos. Como alternativa, o instalador por usuário cria um atalho no menu Iniciar. Baixar o código-fonte pelo botão Code traz os fontes e a edição web antiga.

## Teste de um minuto

1. Pressione F5 no conversor inicial, digite 25 e clique em Converter. O resultado é 77 °F.
2. Em Interface, mova os controles e ajuste a alça inferior direita. Selecione um botão e abra Sinapses. Arraste os nós pelo título. Clique numa saída e depois na entrada de destino. Clique no fio para desfazer uma ligação. O caminho vermelho representa Senão.
3. Ctrl+roda ajusta o zoom e o botão central move o canvas. Ctrl+K abre comandos. Ctrl+S e Ctrl+Shift+S salvam. Ctrl+Z e Ctrl+Y percorrem o histórico.
4. Em Novo experimente a condição com as notas 4 e 8. Para compartilhar valores entre botões na mesma execução, use nomes iniciados por @ com Guardar e Ler. Funções importadas usam o formato declarativo .synmod.

## Saídas

- **Windows** gera uma pasta com Aplicativo.exe e app.synapse. O player lê o projeto ao lado dele. Copie ambos. A saída usa o mesmo motor da prévia, sem exigir o Studio.
- **Site** gera index.html independente. O designer compartilha o canvas de 800 unidades e oferece referências de largura. Teste o layout no navegador. Abaixo de 540 px, o site usa coluna na ordem da hierarquia.
- **Android** gera projeto Android Studio com Java, Gradle 8.9, JDK 17 e SDK 35. Abra a pasta gerada e compile :app:assembleDebug. Antes de publicar, personalize applicationId, nome, ícone e assinatura. A saída é vertical e aceita título, texto, campo, botão, resultado, condições, conversões e operações simples. O APK de teste do CI contém o conversor de exemplo, não o editor.
- Linux, macOS e iOS não têm compilador nativo nesta versão. A edição web 0.2 abaixo permanece separada para recursos como geração de API, PDFs e câmera.

## Ferramentas

- **Servidor** usa o servidor estático do EZhost com Node.js no endereço local 127.0.0.1:8788. Aponte para uma pasta dedicada sem dados confidenciais.
- **Banco** acessa arquivos SQLite com o mecanismo do Windows. Execute uma instrução por vez. Dê preferência a uma cópia durante os testes. A visualização limita os resultados a 500 linhas. O nó de URL MySQL não estabelece conexão com MariaDB.
- **Áudio** processa uma cópia de WAV PCM 16 bits mono/estéreo, até 128 MB, com ganho de ±24 dB, passa-altas e compressão estática. Não há processamento de microfone ao vivo.
- **Scripts** executa um arquivo local escolhido manualmente com Node.js ou Python no PATH. Revise o arquivo antes de confirmar. Scripts têm as permissões do usuário. Parar encerra o processo iniciado, sem garantia sobre descendentes independentes.

## Desenvolvimento

Em Windows x64, execute `native\build.cmd`. O script compila com o compilador do .NET Framework, prepara native/out, testa o runtime e renderiza as telas. O CI usa Inno Setup para o instalador e compila o Android de exemplo. Não substitua o player por um arquivo obtido de fonte desconhecida.

A Rune serviu de referência para a divisão dos painéis, curvas de conexão e zoom. A implementação WPF é própria. Há adaptações do EZlabel (Code 128C), EZvoice (ganho), Sonar (absorção) e EZhost. Projetos antigos são importados como cópia. Se houver recurso incompatível, preserve o original. O formato 3 não é retrocompatível com o editor 0.2.

---

## Edição anterior · Web 0.2.0


## Começar

Extraia o projeto e abra index.html em Edge ou Chrome. Não há instalação obrigatória na edição básica. Em Novo, escolha Condição. Execute com notas 5 e 8. Volte à interface, selecione o botão e clique em Sinapses para abrir o grafo maior.

- Em Livre, arraste os componentes pela área central, use os últimos 16 px à direita para largura ou edite X, Y e largura. A grade é de 8 unidades numa base de 800. No HTML exportado, telas de até 540 px reorganizam o layout em coluna. Na estrutura, arraste para ordenar. Tabelas, gráficos e abas usam uma linha por registro, com campos separados por ponto e vírgula.
- Crie abas de projeto com Novo ou Abrir. Cada projeto tem histórico separado. Salve cada .synapse antes de fechar. Abre projetos da versão anterior e grava o formato 2. Ctrl+S, Ctrl+Z e Ctrl+Y funcionam fora dos campos.
- Conecte um pino de saída e depois o destino. Clique no fio para desconectar. Se ≥ usa a saída amarela para verdadeiro e a vermelha para falso. Informe um valor ou selecione um segundo campo. Ciclos são recusados. Repetir texto é limitado a 100 cópias.
- Guardar e Ler usam nomes locais por clique. Prefixe com @ para compartilhar entre botões durante uma execução. Funções aceita até 16 etapas de texto e cálculo e importa/exporta arquivos .synmod declarativos. Módulos mostra as operações e exporta manifestos. Console mostra o percurso sem registrar valores de entrada.
- Botões aceitam Alt + tecla e evento ao editar a entrada. Câmera e tela usam prévia local com autorização do navegador. Não há transmissão de rede. Pode ser necessário localhost. A troca de projeto interrompe a captura.

## Saídas

Exportar HTML gera uma página independente. API baixa código Node.js para fluxos de texto e números. Revise o arquivo e rode com Node 22 ou mais recente, por exemplo `node Servidor.cjs`. GET http://127.0.0.1:8787/ lista rotas e campos. POST /run/3 recebe application/json com {"2":"bom dia"} para o exemplo Backend. A API é local, sem persistência ou publicação remota. Não aceita requisições com Origin de navegador.

## Motores e testes

- Sem dependências externas, rode `node stage.cjs` e `node test.cjs` no Windows com Edge ou defina BROWSER_EXE. Use `npm start` para servir a edição preparada em 127.0.0.1:8788. O servidor vem de EZhost. Para servir apenas um site local separado, use `node modules/host.cjs pasta-do-site`. Escolha uma pasta dedicada, sem arquivos privados.
- PDF opcional do EZlabel para etiquetas Mercado Livre. Execute `npm install --ignore-scripts`, `npm run pdf` e `npm start`. Na edição equipada, conecte Arquivo → Etiquetas PDF → Saída. O PDF é local ao Studio e não é exportado para HTML/API. Code 128C funciona sem instalação.
- Desktop em desenvolvimento para Windows x64 com Node, Rust MSVC, ferramentas C++ e WebView2. Use `npx --yes @tauri-apps/cli@2 build`. A validação do GitHub não publica instaladores.

## Integrações e limites

Rune inspirou o editor, os ícones, curvas e zoom. EZbot e EZhost identificam projetos por pasta. EZmysql gera a URL local. EZguard calcula SHA-256, sem varredura antivírus. EZvoice usa filtros Web Audio para WAV mono 48 kHz. Sonar estima absorção com quatro números separados por espaços (RT60 em segundos e três dimensões em metros). Os componentes de captura e atalhos usam APIs web. Não há controle Arduino, tracking VRM, streaming para TV, execução de bots, provisionamento MariaDB ou build mobile nativo. A exportação de executáveis de projetos continua desativada.

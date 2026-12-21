# Synapse Studio 3.3 · Windows x64

Desenhe telas, conecte a lógica em nós e teste o resultado dentro do editor. Comece com uma prancheta em branco ou edite um dos seis modelos da tela inicial.

![Prancheta de um portfólio com camadas, régua, ferramentas e propriedades](docs/estudio-3.3.jpg)

[Início](docs/inicio-3.3.jpg) · [Editor de aplicativos](docs/aplicativo-3.3.jpg) · [Editor de nós](docs/sinapses-3.3.jpg) · [Servidor](docs/servidor-3.3.jpg) · [Banco](docs/banco-3.3.jpg) · [Áudio](docs/audio-3.3.jpg)

Editor e player próprios em C# e WPF. A interface desktop não depende de HTML, navegador, WebView, Tauri ou Node.js. Use Windows 10/11 x64 com .NET Framework 4.8. Node.js e Python são opcionais para os painéis que os usam.

**Segurança** — O Defender sinalizou Synapse.exe da 0.1.0. Não restaure nem execute aquela versão. A 3.3 usa um projeto WPF separado, sem o lançador antigo. Os binários não têm assinatura comercial. Mantenha a proteção ativa.

## Instalação

Baixe o instalador ou o portátil em [Releases](https://github.com/CaioDamascenoLK/SynapseEngine/releases/latest). Cada versão que chega na main é publicada pelo GitHub Actions. As [compilações de cada commit](https://github.com/CaioDamascenoLK/SynapseEngine/actions/workflows/native.yml) ficam em Actions, pedem login e expiram.

No portátil, extraia a pasta inteira e abra **SynapseStudio.exe**. Mantenha os componentes da pasta juntos. Como alternativa, o instalador por usuário cria um atalho no menu Iniciar. Baixar o código-fonte pelo botão Code traz os fontes e a edição web antiga.

## Experimente o editor

- **Tratador de voz** — Pressione F5, escolha ou solte um WAV e clique em Tratar e ouvir. O fluxo corta os graves, comprime e normaliza em segundo plano. Salvar cópia tratada pergunta o destino e preserva o original.
- **Lista organizada** — Cole itens, um por linha. A lista sai em ordem e sem repetidos enquanto você digita.
- **Pulso · Controles** — Pressione F5, arraste o controle de intensidade e desmarque Mostrar luz. Volte ao editor e abra Sinapses. O botão Aplicar brilho controla a opacidade da lâmpada. Atualizar estado liga a caixa de seleção à visibilidade e a uma condição.

- **Forma · Portfólio** — Arraste o título, dê dois cliques no texto e troque a imagem. Selecione o ícone de celular e ajuste a composição. Em Site, edite a descrição da página, confira o código HTML e exporte para uma pasta vazia. Troque o endereço de exemplo do link antes de publicar.
- **Prisma · Conversor** — Selecione o botão Converter e abra **Editar fluxo**. Pressione F5, digite 25 e clique em Converter. O resultado esperado é 77 °F.
- **Resultado da prova** — Abra Sinapses e teste as notas 4 e 8. Arraste os nós pelo título. Clique em uma saída e depois na entrada de destino para conectar. Clique no fio para remover a ligação. O caminho vermelho representa Senão.

## Sinapses

![Nós de uma condição com entrada, duas saídas e minimapa](docs/sinapses-3.3.jpg)

Arraste o fundo para navegar em qualquer direção. A roda aproxima e afasta ao redor do ponteiro. Clique no minimapa para saltar até uma região. A tecla **F** enquadra todo o fluxo e **Shift+F** enquadra a seleção.

- **Cada fio tem um tipo e uma cor**: texto, número, lista, tabela, arquivo ou áudio. Número, lista e tabela viram texto sozinhos, texto vira número e tabela vira lista pela primeira coluna. Outras combinações são recusadas com a explicação, e um fio incompatível aparece tracejado em vermelho.
- Puxe um pino até outro nó para ligar. Solte no vazio para criar o próximo nó já filtrado pelo tipo. O valor é editado no próprio nó.
- Depois de executar, cada nó mostra o último valor que passou por ele.
- Fluxos com arquivo, banco ou áudio rodam em segundo plano. O botão vira Cancelar enquanto isso.
- Use **Shift + arraste** no fundo para desenhar uma caixa de seleção. **Shift + clique** adiciona ou remove um nó. **Ctrl+D** duplica as operações selecionadas. Conecte as cópias antes de executar.
- Arraste uma operação da esquerda até o canvas ou clique com o botão direito no local desejado. Para inserir em um ramo específico, selecione o pino de saída desse ramo e uma operação da lista lateral.
- Selecione **Ao alterar a entrada** para atualizar o resultado automaticamente. Os nós de interface alteram texto, cor de fundo, visibilidade ou opacidade de uma camada. Defina a camada de destino. Deixe o argumento vazio para usar o valor que passa pelo nó.
- A validação exige uma entrada, uma saída, caminhos conectados e ausência de ciclos. O limite é de 64 nós por evento.

## Moldes e controles

No painel inferior, escolha **Moldes** para inserir um formulário ou o conjunto Pulso. Para criar seu próprio molde, selecione as camadas, incluindo botões e os controles que eles referenciam. Use **Salvar seleção** e depois **Inserir molde** em outro projeto. Cada inserção cria uma cópia editável com identificadores novos. O formato `.synpart` é próprio do Synapse e aceita apenas nós internos.

O painel pode agrupar as camadas que estiverem totalmente dentro dele pelo inspetor. Desagrupe para editar os controles individualmente. A biblioteca inclui área de texto, caixa de seleção, lista, linha, controle deslizante e progresso. No fluxo, a caixa envia 1 ou 0, a lista envia o texto escolhido e o controle deslizante fornece um número de 0 a 100.

## Controles da prancheta

| Ação | Atalho ou gesto |
| --- | --- |
| Selecionar uma ou mais camadas | V, arraste no fundo ou Shift + clique |
| Navegar e aproximar | Espaço + arraste ou botão central, roda para zoom no cursor |
| Enquadrar ou ocultar painéis | F ou Tab |
| Desenhar texto, retângulo ou elipse | T, R ou O e arraste |
| Mover com precisão | Setas para 1 px, Shift + setas para 10 px |
| Ignorar o encaixe | Segure Alt ao arrastar |
| Duplicar, agrupar ou desagrupar | Ctrl+D, Ctrl+G ou Ctrl+Shift+G |
| Salvar ou salvar como | Ctrl+S ou Ctrl+Shift+S |
| Desfazer ou refazer na aba ativa | Ctrl+Z ou Ctrl+Y |
| Buscar comandos | Ctrl+K |

Arraste os divisores para ajustar os painéis. A prancheta define o recorte da saída. Mantenha elementos em edição fora dela e use Camadas para recuperá-los. Imagens fazem parte do projeto salvo. O histórico de edição fica na memória de cada aba.

## Saídas

- **Windows** gera uma pasta com Aplicativo.exe e app.synapse. O player lê o projeto ao lado dele. Copie ambos. A saída usa o mesmo motor da prévia, sem exigir o Studio.
- **Site** gera um index.html independente. Cada variante guarda posição, dimensões e tamanho de fonte. Crie as variantes pelos ícones de dispositivo e revise os textos. Abaixo de 600 px o navegador usa a versão celular de 390 px, se disponível. Abaixo de 1000 px usa a de tablet de 768 px quando a de celular não se aplica. Na ausência de variantes, reduz a composição desktop proporcionalmente. O conteúdo e as cores são compartilhados.
- **Android** gera projeto Android Studio com Java, Gradle 8.9, JDK 17 e SDK 35. Abra a pasta gerada e compile :app:assembleDebug. Antes de publicar, personalize applicationId, nome, ícone e assinatura. A saída é vertical e aceita título, texto, campo, botão, resultado, condições, conversões e operações simples. O [APK de teste](https://github.com/CaioDamascenoLK/SynapseEngine/actions/runs/50759745195/artifacts/17419098804) contém um conversor simples. Essa saída ainda não oferece o layout livre, as formas, as imagens de Prisma ou os controles e nós novos de Pulso.
- Os nós de lista, tabela, banco, áudio e salvar arquivo funcionam só na saída Windows. O site aceita os demais, incluindo Se igual e Se contém, e avisa qual nó impede a exportação.
- Linux, macOS e iOS não têm compilador nativo nesta versão. A edição web 0.2 abaixo permanece separada para recursos como geração de API, PDFs e câmera.

## Ferramentas

- **Sinapses** permite procurar operações por nome. Use nomes iniciados por @ em Guardar e Ler para compartilhar valores entre botões durante uma execução. Funções importadas usam o formato declarativo .synmod.
- **[Servidor](docs/servidor-3.3.jpg)** usa EZhost com Node.js em 127.0.0.1:8788. Escolha Iniciar projeto para gerar a prévia local e Abrir no navegador para visualizar. Depois de editar, use Usar projeto ativo. Para servir uma pasta, selecione uma pasta dedicada sem dados privados, com index.html. O painel guarda as últimas 120 requisições em memória e estima os bytes transferidos, incluindo cabeçalhos.
- **[Banco](docs/banco-3.3.jpg)** começa com um catálogo SQLite temporário. Use Abrir SQLite ou Novo banco para trabalhar com arquivos próprios. Clique numa tabela ou visão para ler os registros. Ctrl+Enter solicita confirmação e executa a primeira instrução. O CSV exporta a grade de prévia, limitada a 500 linhas e sujeita a corte de texto extenso. O nó de URL MySQL não estabelece conexão com MariaDB.
- **[Áudio](docs/audio-3.3.jpg)** aceita WAV PCM de 16 bits, mono ou estéreo, até 128 MB. A é o original. B mostra uma estimativa pelo ganho até calcular a prévia com os filtros. Clique na forma de onda para navegar e use Ouvir A ou Ouvir B para comparar. Ganho de ±24 dB, passa-altas de 85 Hz, compressor estático de 4:1 e aviso de saturação. Exporte com outro nome.
- **Scripts** executa um arquivo local escolhido manualmente com Node.js ou Python no PATH. Revise o arquivo antes de confirmar. Scripts têm as permissões do usuário. Parar encerra o processo iniciado, sem garantia sobre descendentes independentes.

## Desenvolvimento

Em Windows x64, execute `native\build.cmd`. O script compila com o compilador do .NET Framework, prepara native/out, testa o runtime e renderiza as telas. Defina SYNAPSE_TEST_HOST=1 antes da compilação para testar o servidor com Node.js e a porta local 8788 disponível. O CI usa Inno Setup para o instalador e compila o Android de exemplo. Não substitua o player por um arquivo obtido de fonte desconhecida.

A versão 3.3 adapta os ícones vetoriais de ed-base.js, o enquadramento de ed-ui.js e as curvas e o zoom de ed-graph.js da Rune ao WPF. O editor divide a interface entre Chrome.cs, Home.cs, Surface.cs, Layers.cs, Designer.cs, Flow.cs, Services.cs, DataDesk.cs e AudioDesk.cs. A prévia e o player usam Core.cs, Types.cs, Tools.cs e Views.cs. Os nós são declarados em Types.cs. A fonte Inter acompanha o editor sob a licença em native/fonts. Há adaptações do EZlabel (Code 128C), EZvoice (ganho), Sonar (absorção) e EZhost. Projetos antigos são importados como cópia. Se houver recurso incompatível, preserve o original. O formato 3 não é retrocompatível com o editor 0.2.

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

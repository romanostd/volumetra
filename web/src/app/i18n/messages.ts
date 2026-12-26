const pt = {
  languageName: 'Português',
  home: {
    link: 'Volumetra, página inicial',
    title: 'Clique numa parede e veja quanto ela mede.',
    intro:
      'O Volumetra abre modelos BIM no navegador e liga cada elemento do 3D às quantidades gravadas no arquivo IFC.',
    open: 'Explorar exemplo',
    upload: 'Testar com o meu IFC',
    examples: 'Escolha um modelo',
    source: 'Código no GitHub',
  },
  examples: {
    house: {
      name: 'Casa térrea',
      description: 'Uma casa mobiliada, com paredes, esquadrias e lajes medidas.',
    },
    building: {
      name: 'Prédio',
      description: 'Vários pavimentos, terraço e a rua em volta. É o maior dos três.',
    },
    'missing-data': {
      name: 'Casa com dados faltando',
      description:
        'Quase metade dos elementos veio sem quantidade, como acontece em projetos reais.',
    },
  },
  viewer: {
    region: 'Modelo 3D',
    loading: 'Abrindo o modelo…',
    error: 'Não foi possível abrir o modelo.',
    retry: 'Tentar de novo',
    hint: 'Arraste para girar, role para aproximar e clique num elemento.',
  },
  upload: {
    title: 'Teste com o seu modelo.',
    intro:
      'Envie um IFC exportado do Revit, do Archicad ou de outro programa e veja o que ele traz de quantidade.',
    choose: 'Escolher um arquivo IFC',
    drop: 'ou solte o arquivo aqui',
    noFile: 'Não tem um IFC à mão?',
    useSample: 'Enviar o arquivo de exemplo',
    downloadSample: 'baixar o exemplo (142 KB)',
    sampleCredit: '© buildingSMART International Ltd., CC BY 4.0',
    limits: (size: string, count: string, hours: string) =>
      `Até ${size} por arquivo e ${count} envios a cada ${hours} horas.`,
    remaining: (count: number) =>
      count === 0
        ? 'Você já usou todos os envios.'
        : count === 1
          ? 'Resta 1 envio.'
          : `Restam ${count} envios.`,
    privacy:
      'O arquivo sai do servidor assim que é lido. As quantidades são apagadas em 24 horas, e o 3D fica só neste navegador.',
    waking: 'Acordando o servidor. Depois de um tempo parado, leva cerca de um minuto.',
    unavailable: 'O servidor não respondeu.',
    compressing: 'Compactando o arquivo…',
    sending: 'Enviando o arquivo',
    checking: 'Conferindo o conteúdo do arquivo…',
    yours: 'Seus envios',
    status: {
      Queued: 'na fila',
      Processing: 'em leitura',
      Completed: 'pronto',
      Failed: 'não foi lido',
    },
    errors: {
      'not-ifc':
        'Este arquivo não é um IFC. Só são aceitos arquivos de texto .ifc, sem compactação.',
      'too-large': 'O arquivo passa do limite de tamanho.',
      'unsupported-schema': 'Esta versão do IFC não é aceita. Exporte como IFC2x3, IFC4 ou IFC4.3.',
      truncated: 'O arquivo está incompleto. Exporte ou baixe de novo.',
      'visitor-limit': 'Você já usou os envios das últimas 24 horas.',
      'daily-limit': 'O site atingiu o limite de envios de hoje. Tente amanhã.',
      unavailable: 'Não foi possível enviar. Tente de novo em alguns minutos.',
    } as Record<string, string>,
    malformed: (line: string) => `O arquivo tem um erro de escrita na linha ${line}.`,
  },
  imported: {
    opening: 'Abrindo o envio…',
    unknown: 'Este envio não está mais disponível.',
    unknownReason: 'Ele pode ter vencido ou ter sido feito em outro navegador.',
    uploadAnother: 'Enviar um arquivo',
    converting: 'Montando o 3D neste navegador…',
    conversionFailed: 'Não foi possível montar o 3D deste arquivo.',
    notHere: 'O 3D fica guardado só no navegador que enviou o arquivo, e não está neste.',
    queued: 'Na fila para leitura das quantidades.',
    reading: 'Lendo as quantidades',
    noElements: 'O arquivo não tem elementos de construção.',
    problems: (count: string) =>
      `Trechos do arquivo que não puderam ser lidos: ${count}. Pode faltar elemento ou quantidade.`,
    failures: {
      Unreadable: 'Não foi possível ler as quantidades deste arquivo.',
      TooComplex: 'O modelo é grande demais para a memória do servidor.',
      Interrupted: 'A leitura caiu três vezes e foi encerrada.',
    },
    expires: (when: string) => `Disponível até ${when}.`,
  },
  explore: {
    unknown: 'Este exemplo não existe.',
    back: 'Ver os exemplos',
    markMissing: 'Pintar o que está sem quantidade',
    hideRoof: 'Esconder o telhado',
    model: 'Modelo',
    converted: 'convertido para exibição no navegador',
  },
  element: {
    title: 'Elemento',
    empty: 'Clique num elemento do modelo ou escolha um na lista abaixo.',
    notFound: 'Este item não é um elemento da construção.',
    type: 'Tipo',
    name: 'Nome',
    noName: 'sem nome',
    quantities: 'Quantidades',
    asRecorded: 'Valores como estão gravados no arquivo.',
    measure: 'Medida',
    value: 'Valor',
    noUnit: '(sem unidade)',
    noQuantity: 'sem quantidade',
    conflicting: 'o arquivo traz valores diferentes',
  },
  list: {
    title: 'Elementos',
    loading: 'Carregando os elementos…',
    error: 'Não foi possível carregar os elementos.',
    missing: (count: string) => `${count} sem quantidade`,
  },
  coverage: (withQuantity: string, total: string) =>
    `${withQuantity} de ${total} elementos com quantidade`,
  types: {
    IfcAirTerminal: 'Terminal de ar',
    IfcBuildingElementProxy: 'Outros',
    IfcChimney: 'Chaminé',
    IfcDoor: 'Porta',
    IfcFlowTerminal: 'Louça e metal',
    IfcFurnishingElement: 'Mobiliário',
    IfcFurniture: 'Mobiliário',
    IfcMember: 'Montante',
    IfcRailing: 'Guarda-corpo',
    IfcRamp: 'Rampa',
    IfcRampFlight: 'Lance de rampa',
    IfcRoof: 'Telhado',
    IfcSlab: 'Laje',
    IfcStair: 'Escada',
    IfcStairFlight: 'Lance de escada',
    IfcWall: 'Parede',
    IfcWallStandardCase: 'Parede',
    IfcWindow: 'Janela',
  } as Record<string, string>,
  quantities: {
    Area: 'Área',
    CrossSectionArea: 'Área da seção',
    GrossArea: 'Área bruta',
    GrossFootprintArea: 'Área bruta em planta',
    GrossSurfaceArea: 'Área bruta da superfície',
    GrossVolume: 'Volume bruto',
    Height: 'Altura',
    Length: 'Comprimento',
    NetArea: 'Área líquida',
    NetSideArea: 'Área líquida da face',
    NetSurfaceArea: 'Área líquida da superfície',
    NetVolume: 'Volume líquido',
    OuterSurfaceArea: 'Área externa',
    Perimeter: 'Perímetro',
    Width: 'Largura',
  } as Record<string, string>,
};

export type Messages = typeof pt;

const en: Messages = {
  languageName: 'English',
  home: {
    link: 'Volumetra, home page',
    title: 'Click a wall and see how much it measures.',
    intro:
      'Volumetra opens BIM models in the browser and links each 3D element to the quantities recorded in the IFC file.',
    open: 'Explore an example',
    upload: 'Try my own IFC',
    examples: 'Choose a model',
    source: 'Source on GitHub',
  },
  examples: {
    house: {
      name: 'Single-storey house',
      description: 'A furnished house with measured walls, openings and slabs.',
    },
    building: {
      name: 'Apartment block',
      description: 'Several storeys, a terrace and the street around it. The largest of the three.',
    },
    'missing-data': {
      name: 'House with missing data',
      description:
        'Almost half of the elements came without quantities, as happens in real projects.',
    },
  },
  viewer: {
    region: '3D model',
    loading: 'Opening the model…',
    error: 'The model could not be opened.',
    retry: 'Try again',
    hint: 'Drag to orbit, scroll to zoom and click an element.',
  },
  upload: {
    title: 'Try it with your own model.',
    intro:
      'Send an IFC exported from Revit, Archicad or another program and see which quantities it carries.',
    choose: 'Choose an IFC file',
    drop: 'or drop the file here',
    noFile: 'No IFC at hand?',
    useSample: 'Send the sample file',
    downloadSample: 'download the sample (142 KB)',
    sampleCredit: '© buildingSMART International Ltd., CC BY 4.0',
    limits: (size, count, hours) =>
      `Up to ${size} per file and ${count} uploads every ${hours} hours.`,
    remaining: (count) =>
      count === 0
        ? 'You have used all your uploads.'
        : count === 1
          ? '1 upload left.'
          : `${count} uploads left.`,
    privacy:
      'The file leaves the server as soon as it is read. The quantities are deleted within 24 hours, and the 3D stays only in this browser.',
    waking: 'Waking the server. After some idle time, it takes about a minute.',
    unavailable: 'The server did not answer.',
    compressing: 'Compressing the file…',
    sending: 'Sending the file',
    checking: 'Checking the file contents…',
    yours: 'Your uploads',
    status: {
      Queued: 'queued',
      Processing: 'being read',
      Completed: 'ready',
      Failed: 'not read',
    },
    errors: {
      'not-ifc':
        'This file is not an IFC. Only plain text .ifc files are accepted, not compressed ones.',
      'too-large': 'The file is over the size limit.',
      'unsupported-schema':
        'This IFC version is not accepted. Export it as IFC2x3, IFC4 or IFC4.3.',
      truncated: 'The file is incomplete. Export or download it again.',
      'visitor-limit': 'You have used your uploads for the last 24 hours.',
      'daily-limit': 'The site has reached its upload limit for today. Try again tomorrow.',
      unavailable: 'The file could not be sent. Try again in a few minutes.',
    },
    malformed: (line) => `The file has a syntax error on line ${line}.`,
  },
  imported: {
    opening: 'Opening the upload…',
    unknown: 'This upload is no longer available.',
    unknownReason: 'It may have expired or been sent from another browser.',
    uploadAnother: 'Upload a file',
    converting: 'Building the 3D in this browser…',
    conversionFailed: 'The 3D for this file could not be built.',
    notHere: 'The 3D is kept only in the browser that sent the file, and it is not in this one.',
    queued: 'Queued for reading the quantities.',
    reading: 'Reading the quantities',
    noElements: 'The file has no building elements.',
    problems: (count) =>
      `Parts of the file that could not be read: ${count}. Elements or quantities may be missing.`,
    failures: {
      Unreadable: 'The quantities in this file could not be read.',
      TooComplex: 'The model is too large for the memory of the server.',
      Interrupted: 'Reading stopped three times and was given up.',
    },
    expires: (when) => `Available until ${when}.`,
  },
  explore: {
    unknown: 'This example does not exist.',
    back: 'See the examples',
    markMissing: 'Paint what has no quantity',
    hideRoof: 'Hide the roof',
    model: 'Model',
    converted: 'converted for display in the browser',
  },
  element: {
    title: 'Element',
    empty: 'Click an element in the model or pick one from the list below.',
    notFound: 'This item is not a building element.',
    type: 'Type',
    name: 'Name',
    noName: 'no name',
    quantities: 'Quantities',
    asRecorded: 'Values as recorded in the file.',
    measure: 'Measure',
    value: 'Value',
    noUnit: '(no unit)',
    noQuantity: 'no quantity',
    conflicting: 'the file has different values',
  },
  list: {
    title: 'Elements',
    loading: 'Loading the elements…',
    error: 'The elements could not be loaded.',
    missing: (count) => `${count} without quantity`,
  },
  coverage: (withQuantity, total) => `${withQuantity} of ${total} elements with quantities`,
  types: {
    IfcAirTerminal: 'Air terminal',
    IfcBuildingElementProxy: 'Other',
    IfcChimney: 'Chimney',
    IfcDoor: 'Door',
    IfcFlowTerminal: 'Plumbing fixture',
    IfcFurnishingElement: 'Furniture',
    IfcFurniture: 'Furniture',
    IfcMember: 'Member',
    IfcRailing: 'Railing',
    IfcRamp: 'Ramp',
    IfcRampFlight: 'Ramp flight',
    IfcRoof: 'Roof',
    IfcSlab: 'Slab',
    IfcStair: 'Stair',
    IfcStairFlight: 'Stair flight',
    IfcWall: 'Wall',
    IfcWallStandardCase: 'Wall',
    IfcWindow: 'Window',
  },
  quantities: {
    Area: 'Area',
    CrossSectionArea: 'Cross-section area',
    GrossArea: 'Gross area',
    GrossFootprintArea: 'Gross footprint area',
    GrossSurfaceArea: 'Gross surface area',
    GrossVolume: 'Gross volume',
    Height: 'Height',
    Length: 'Length',
    NetArea: 'Net area',
    NetSideArea: 'Net side area',
    NetSurfaceArea: 'Net surface area',
    NetVolume: 'Net volume',
    OuterSurfaceArea: 'Outer surface area',
    Perimeter: 'Perimeter',
    Width: 'Width',
  },
};

export const MESSAGES = { 'pt-BR': pt, en };

export type Language = keyof typeof MESSAGES;

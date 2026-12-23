using Cultiva.API.Domain.Enums;

namespace Cultiva.API.Application.Services.Studio;

/// <summary>Etapas e prompts criados no primeiro uso. Depois disso o usuário muda como quiser na configuração.</summary>
public static class StudioModelosPadrao
{
    public record Prompt(string Titulo, string Texto);

    public record Etapa(StudioEtapaTipo Tipo, StudioFase Fase, string Nome, string Dica, string[] Checklist,
        Prompt[] Prompts, string? FerramentaNome = null, string? FerramentaUrl = null);

    private const string Claude = "https://claude.ai/new";
    private const string Gemini = "https://gemini.google.com/app";
    private const string Canva = "https://www.canva.com/";
    private const string YoutubeStudio = "https://studio.youtube.com/";

    public static readonly Etapa[] Etapas =
    [
        new(StudioEtapaTipo.Ideia, StudioFase.Planejamento, "Ideia",
            "O que é o vídeo, para quem e por que alguém clicaria nele.",
            ["Definir a promessa do vídeo em uma frase", "Ver se já existe vídeo parecido e o que o meu terá de diferente"],
            [
                new("Avaliar e melhorar a ideia", """
                    Avalie esta ideia de vídeo para o YouTube.

                    Vídeo: {{titulo}}
                    Local: {{local}}
                    Ideia: {{ideia}}

                    Responda com:
                    1. A promessa do vídeo em uma frase.
                    2. O ponto forte e o ponto fraco da ideia.
                    3. Três ângulos diferentes para contar a mesma história, do mais seguro ao mais ousado.
                    4. Cinco perguntas que o público faria e que o vídeo precisa responder.
                    """)
            ]),

        new(StudioEtapaTipo.Roteiro, StudioFase.Planejamento, "Roteiro e pesquisa",
            "Fatos conferidos, começo forte e lista do que gravar.",
            ["Conferir datas, nomes e fatos", "Escrever os primeiros 30 segundos", "Listar as cenas e as fotos para gravar"],
            [
                new("Roteiro em tópicos", """
                    Monte um roteiro para ser falado em voz alta, em tópicos curtos.

                    Vídeo: {{titulo}}
                    Local: {{local}}
                    Ideia: {{ideia}}

                    Quero:
                    - 3 opções de gancho para os primeiros 30 segundos.
                    - Desenvolvimento em 6 a 12 tópicos, na ordem de gravação.
                    - 2 chamadas para inscrição que entrem de forma natural na história.
                    - 1 finalização que puxe para outro vídeo.
                    - Lista de cenas de apoio e de fotos para a thumb.
                    """),
                new("Pesquisa do lugar", """
                    Pesquise sobre {{local}} para o vídeo "{{titulo}}".
                    Traga história, curiosidades pouco conhecidas, números e erros comuns que as pessoas repetem.
                    Cite a fonte de cada informação e separe o que é fato do que é lenda.

                    Ideia do vídeo: {{ideia}}
                    """)
            ]),

        new(StudioEtapaTipo.Gravacao, StudioFase.Producao, "Gravação",
            "No local: falas, cenas de apoio e fotos para a thumb.",
            ["Baterias e cartões prontos", "Gravar as falas", "Gravar as cenas de apoio", "Tirar fotos pensando na thumb", "Copiar os cartões e fazer o backup"],
            []),

        new(StudioEtapaTipo.Edicao, StudioFase.Producao, "Edição",
            "Feita no seu editor. Aqui ficam só as anotações e a conferência final.",
            ["Montagem e cortes", "Música com licença para o YouTube", "Assistir inteiro antes de exportar", "Exportar o vídeo", "Exportar o áudio do vídeo já editado"],
            []),

        new(StudioEtapaTipo.Transcricao, StudioFase.Producao, "Transcrição do áudio",
            "Use o áudio exportado do vídeo já editado: assim os tempos dos capítulos batem com o vídeo.",
            [], []),

        new(StudioEtapaTipo.ThumbFotos, StudioFase.Thumbnail, "Escolher as fotos base",
            "Separe de 3 a 5 fotos e anote onde estão.",
            ["Rosto com expressão clara, se houver pessoa", "Um elemento principal, fácil de entender em tamanho pequeno", "Fundo sem poluição"],
            []),

        new(StudioEtapaTipo.ThumbConceito, StudioFase.Thumbnail, "Criar a thumb no Claude",
            "Envie as fotos ao Claude com o prompt e guarde aqui os conceitos escolhidos.",
            ["Enviar as fotos base", "Escolher os conceitos"],
            [
                new("3 conceitos de thumb", """
                    Crie 3 conceitos de thumbnail para este vídeo do YouTube, bem diferentes entre si. Use como base as fotos que vou enviar.

                    Vídeo: {{titulo}}
                    Local: {{local}}
                    Ideia: {{ideia}}

                    Para cada conceito, escreva:
                    - A emoção ou curiosidade que faz a pessoa clicar.
                    - A composição: elemento principal, fundo, luz e cores.
                    - O texto da thumb, com no máximo 4 palavras, que não repita o título.
                    - Um prompt pronto para gerador de imagem, em 16:9, SEM nenhum texto dentro da imagem e com espaço livre para o texto.
                    """),
                new("Conceitos a partir da transcrição", """
                    Leia a transcrição e encontre os 3 momentos com maior potencial de clique.
                    Para cada um, sugira um conceito de thumbnail: composição, texto de até 4 palavras e um prompt de imagem em 16:9 sem texto.

                    Vídeo: {{titulo}}

                    {{transcricao}}
                    """)
            ], "Claude", Claude),

        new(StudioEtapaTipo.ThumbGeracao, StudioFase.Thumbnail, "Gerar as thumbs no Gemini",
            "Use os prompts dos conceitos escolhidos, sempre sem texto na imagem.",
            ["Gerar as variações", "Conferir rostos, mãos e placas", "Baixar as melhores"],
            [
                new("Gerar com a foto base", """
                    Use a foto enviada como base e crie uma thumbnail de YouTube em 16:9, realista e com alto contraste.
                    Mantenha o rosto e o lugar fiéis à foto. Não escreva nenhum texto na imagem. Deixe espaço livre para o texto.

                    Conceito:
                    {{conceito_thumb}}
                    """)
            ], "Gemini", Gemini),

        new(StudioEtapaTipo.ThumbTexto, StudioFase.Thumbnail, "Texto e acabamento no Canva",
            "Coloque o texto e finalize as thumbs.",
            ["Texto com até 4 palavras", "Legível no tamanho do celular", "Nada importante no canto inferior direito (o tempo do vídeo cobre)"],
            [
                new("Opções de texto para a thumb", """
                    Sugira 10 textos para a thumbnail deste vídeo, com no máximo 4 palavras cada.
                    Eles devem completar o título, sem repetir.

                    Vídeo: {{titulo}}
                    Título final: {{titulo_final}}
                    Conceito: {{conceito_thumb}}
                    """)
            ], "Canva", Canva),

        new(StudioEtapaTipo.ThumbExportar, StudioFase.Thumbnail, "Exportar as thumbs prontas",
            "Anote a pasta das versões finais.",
            ["1280 x 720 ou maior, até 2 MB", "Exportar de 2 a 3 versões para o teste A/B do YouTube"],
            []),

        new(StudioEtapaTipo.Metadados, StudioFase.Publicacao, "Título, descrição e capítulos",
            "A IA lê a transcrição e propõe tudo. Você escolhe e ajusta.",
            ["O título combina com a thumb", "Conferir nomes de pessoas e lugares", "Conferir os tempos dos capítulos"],
            [
                new("Título com curiosidade", """
                    Dê preferência a títulos que abram uma curiosidade verdadeira, com o nome do lugar perto do começo e até 60 caracteres.
                    A descrição deve começar com duas frases que façam sentido sozinhas, porque são as que aparecem na busca.
                    """)
            ]),

        new(StudioEtapaTipo.Publicar, StudioFase.Publicacao, "Subir e configurar o vídeo",
            "Copie os textos da etapa anterior e depois cole aqui o link do vídeo.",
            ["Subir o vídeo e a thumb", "Colar título, descrição e tags", "Enviar a legenda (.srt)", "Escolher a playlist", "Tela final e cards", "Informar se não é conteúdo para crianças", "Agendar ou publicar", "Fixar o comentário"],
            [], "YouTube Studio", YoutubeStudio),

        new(StudioEtapaTipo.Shorts, StudioFase.PosPublicacao, "Shorts do vídeo",
            "Trechos que funcionam sozinhos e levam ao vídeo completo.",
            ["Escolher os trechos", "Cortar na vertical", "Publicar com link para o vídeo completo"],
            [
                new("Encontrar shorts na transcrição", """
                    Encontre de 3 a 5 trechos desta transcrição que funcionem sozinhos como short, com 20 a 60 segundos.

                    Para cada trecho, escreva:
                    - Início e fim, usando os tempos da transcrição.
                    - A frase de gancho dos 3 primeiros segundos.
                    - Título do short e legenda curta com hashtags.
                    - Por que o trecho funciona sem o resto do vídeo.

                    Vídeo: {{titulo}}

                    {{transcricao}}
                    """)
            ]),

        new(StudioEtapaTipo.Divulgacao, StudioFase.PosPublicacao, "Divulgação",
            "As primeiras horas ajudam o YouTube a entender o vídeo.",
            ["Post na aba Comunidade", "Instagram (story e feed)", "Responder aos primeiros comentários"],
            [
                new("Textos de divulgação", """
                    Escreva os textos para divulgar este vídeo:
                    1. Post curto para a aba Comunidade do YouTube, com uma pergunta.
                    2. Legenda para o Instagram, com hashtags.
                    3. Mensagem curta para WhatsApp.

                    Vídeo: {{titulo_final}}
                    Descrição: {{descricao}}
                    """)
            ]),

        new(StudioEtapaTipo.Resultados, StudioFase.PosPublicacao, "Acompanhar os resultados",
            "Veja os números depois de 48 horas e de 7 dias e anote o que aprendeu.",
            ["CTR e retenção em 48 horas", "Trocar thumb ou título se o CTR estiver baixo", "Revisar em 7 dias", "Anotar o que repetir e o que evitar"],
            [], "YouTube Studio", YoutubeStudio)
    ];
}

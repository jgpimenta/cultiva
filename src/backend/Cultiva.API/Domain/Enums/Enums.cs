namespace Cultiva.API.Domain.Enums;

public enum UserRole
{
    PlatformAdmin = 1,
    OrganizationManager = 2,
    Producer = 3,
    Collaborator = 4,
    Viewer = 5
}

public enum ProjectRole
{
    Owner = 1,
    Manager = 2,
    Collaborator = 3,
    Viewer = 4
}

public enum ProjectStatus
{
    Draft = 1,
    UnderReview = 2,
    Approved = 3,
    InProgress = 4,
    AccountRendering = 5,   // Prestação de contas
    Completed = 6,
    Cancelled = 7
}

public enum EventType
{
    Rehearsal = 1,       // Ensaio
    Recording = 2,       // Gravação
    Presentation = 3,    // Apresentação / Show / Espetáculo
    Exhibition = 4,      // Exposição
    Workshop = 5,        // Oficina / Workshop
    Meeting = 6,         // Reunião de equipe
    PressConference = 7, // Coletiva de imprensa
    Deadline = 8,        // Prazo (entrega, prestação de contas, etc.)
    Other = 99
}

public enum CulturalSegment
{
    Music = 1,
    Audiovisual = 2,
    VisualArts = 3,
    Literature = 4,
    Heritage = 5,
    Circus = 6,
    Dance = 7,
    Theater = 8,
    Other = 99
}

public enum TaskStatus
{
    Todo = 1,
    InProgress = 2,
    Blocked = 3,
    Done = 4,
    Cancelled = 5
}

public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum DocumentType
{
    WorkPlan = 1,        // Plano de trabalho
    Budget = 2,          // Orçamento
    Contract = 3,        // Contrato
    AccountRendering = 4,// Prestação de contas
    Media = 5,           // Material de divulgação
    Other = 99
}
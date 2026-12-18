namespace DevMania.Domain.Enums;

/// <summary>Tipo de erro de uma tentativa (seção 7.2).</summary>
public enum ErrorType
{
    None = 0,
    Syntax = 1,
    Runtime = 2,
    Timeout = 3,
    WrongAnswer = 4
}

using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;

namespace DevMania.Infrastructure.Data;

/// <summary>
/// Unidade de trabalho sobre o <see cref="DevManiaDbContext"/>. Toda operação que mexe em saldo
/// roda aqui dentro de uma transação; o token <c>Version</c> do perfil detecta escrita
/// simultânea, e a operação é repetida do zero até <see cref="MaxAttempts"/> vezes.
/// </summary>
public sealed class UnitOfWork(DevManiaDbContext db, ILogger<UnitOfWork> logger) : IUnitOfWork
{
    public const int MaxAttempts = 3;

    /// <summary>Código do MySQL para chave duplicada (ER_DUP_ENTRY).</summary>
    private const int DuplicateEntryError = 1062;

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException && IsDuplicateKey(ex))
        {
            throw new UniqueConstraintViolationException(ex);
        }
    }

    public void ClearTracking() => db.ChangeTracker.Clear();

    private static bool IsDuplicateKey(Exception ex)
    {
        for (var current = ex.InnerException; current is not null; current = current.InnerException)
        {
            if (current is MySqlException { Number: DuplicateEntryError })
            {
                return true;
            }
        }

        return false;
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        // Já dentro de uma transação (chamada aninhada): participa dela.
        if (db.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        for (var attempt = 1; ; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                db.ChangeTracker.Clear();

                if (attempt >= MaxAttempts)
                {
                    logger.LogWarning(ex, "Conflito de concorrência persistiu após {Attempts} tentativas", attempt);
                    throw new ConcurrencyConflictException();
                }

                logger.LogInformation("Conflito de concorrência; repetindo a operação (tentativa {Attempt})", attempt + 1);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                db.ChangeTracker.Clear();
                throw;
            }
        }
    }
}

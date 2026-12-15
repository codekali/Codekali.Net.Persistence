using Codekali.Net.Persistence.UoW;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;

namespace Codekali.Net.Persistence.EFCore
{
    /// <summary>
    /// Implements Unit of work for Entity Framework.
    /// </summary>
    /// <remarks>
    /// Creates a new <see cref="EFCoreUnitOfWork{TDbContext}"/>.
    /// </remarks>
    public class EFCoreUnitOfWork<TDbContext>(TDbContext dbContext) : UnitOfWork
        where TDbContext : DbContext
    {
        private bool disposed = false;

        /// <summary>
        /// Persists all pending changes to the underlying database.
        /// </summary>
        public override void SaveChanges()
        {
            dbContext.SaveChanges();
        }

        /// <summary>
        /// Asynchronously saves all changes made in the context and clears the change tracker.
        /// </summary>
        /// <remarks>The change tracker is cleared only after a successful save. SQL Server errors are
        /// rethrown as SqlException; concurrency and other provider errors retain their original exceptions.</remarks>
        /// <returns>A task that represents the asynchronous save operation.</returns>
        public override async Task SaveChangesAsync()
        {
            try
            {
                await dbContext.SaveChangesAsync();
                dbContext.ChangeTracker.Clear();
            }
            catch (DbUpdateException ex)
            {
                // Preserve concurrency errors and errors from providers other than SQL Server.
                if (ex is DbUpdateConcurrencyException || ex.GetBaseException() is not SqlException sqlException)
                {
                    throw;
                }

                // Retain SQL Server error details and the original provider stack trace.
                ExceptionDispatchInfo.Capture(sqlException).Throw();
            }
        }

        /// <summary>
        /// Releases resources used by the unit of work.
        /// </summary>
        /// <param name="disposing">true to release managed and unmanaged resources; false to release unmanaged resources only.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposed)
                return;

            disposed = true;

            base.Dispose(disposing);
        }

    }
}


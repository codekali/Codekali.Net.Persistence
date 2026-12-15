using Codekali.Net.Persistence.EFCore;
using Codekali.Net.Persistence.EFNoSQL;
using Codekali.Net.Persistence.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace Codekali.Net.Persistence.Tests;

public sealed class CompatibilityTests
{
    [Fact]
    public async Task Repository_round_trip_with_related_data_and_raw_sql()
    {
        await using var store = await Store.CreateAsync();
        var manager = new EFCoreUnitOfWorkManager<TestContext>(store.Context);
        var repository = manager.Repository<Product>();
        using var work = manager.Begin();
        await repository.InsertAsync(new Product { Id = 1, Name = "First", Quantity = 2,
            Category = new Category { Id = 1, Name = "Tools" } });
        await work.SaveChangesAsync();
        var product = await repository.FindIncludeAsync(p => p.Id == 1, p => p.Category);
        Assert.Equal("Tools", product.Category.Name);
        product.Name = "Updated";
        await repository.UpdateAsync(product);
        await work.SaveChangesAsync();
        Assert.True(await repository.AnyAsync(p => p.Name == "Updated"));
        await repository.ExecuteSqlCommandAsync("UPDATE Products SET Quantity = {0} WHERE Id = {1}", 7, 1);
        Assert.Equal(7, (await repository.FindAsync(p => p.Id == 1)).Quantity);
        repository.Delete(await repository.FindAsync(p => p.Id == 1));
        await work.SaveChangesAsync();
        Assert.Equal(0, await repository.CountAsync());
    }

    [Fact]
    public async Task Value_type_selectors_update_only_selected_fields()
    {
        await using var store = await Store.CreateAsync();
        store.Context.Products.Add(new Product { Id = 1, Name = "Original", Quantity = 1 });
        await store.Context.SaveChangesAsync();
        store.Context.ChangeTracker.Clear();
        var manager = new EFCoreUnitOfWorkManager<TestContext>(store.Context);
        var repository = manager.Repository<Product>();
        var changed = new Product { Id = 1, Name = "Do not save", Quantity = 5 };
        await repository.UpdateFieldsAsync(changed, p => p.Quantity);
        using var work = manager.Begin();
        await work.SaveChangesAsync();
        var actual = await repository.FindAsync(p => p.Id == 1);
        Assert.Equal("Original", actual.Name);
        Assert.Equal(5, actual.Quantity);
        repository.UpdateSingleField(actual, p => p.Quantity, 9);
        await work.SaveChangesAsync();
        Assert.Equal(9, (await repository.FindAsync(p => p.Id == 1)).Quantity);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Database_errors_preserve_the_provider_exception(bool asynchronous)
    {
        await using var store = await Store.CreateAsync();
        store.Context.Products.AddRange(new Product { Id = 1, Name = "Duplicate" },
            new Product { Id = 2, Name = "Duplicate" });
        using var work = new EFCoreUnitOfWork<TestContext>(store.Context);
        var exception = asynchronous
            ? await Assert.ThrowsAsync<DbUpdateException>(() => work.SaveChangesAsync())
            : Assert.Throws<DbUpdateException>(() => work.SaveChanges());
        Assert.IsType<SqliteException>(exception.InnerException);
    }

    [Fact]
    public async Task DetachLocal_detaches_the_matching_entity_only()
    {
        await using var store = await Store.CreateAsync();
        var first = new Product { Id = 1, Name = "First" };
        var second = new Product { Id = 2, Name = "Second" };
        store.Context.AddRange(first, second);
        await store.Context.SaveChangesAsync();
        var repository = new EFCoreUnitOfWorkManager<TestContext>(store.Context).Repository<Product>();
        var replacement = new Product { Id = 2, Name = "Replacement" };
        repository.DetachLocal(replacement, "2");
        Assert.Equal(EntityState.Unchanged, store.Context.Entry(first).State);
        Assert.Equal(EntityState.Detached, store.Context.Entry(second).State);
        Assert.Equal(EntityState.Modified, store.Context.Entry(replacement).State);
    }

    [Fact]
    public async Task Mongo_delete_waits_for_the_driver_and_propagates_errors()
    {
        var completion = new TaskCompletionSource<Document>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var collection = new Mock<IMongoCollection<Document>>();
        collection.Setup(c => c.FindOneAndDeleteAsync(
                It.IsAny<FilterDefinition<Document>>(),
                It.IsAny<FindOneAndDeleteOptions<Document, Document>>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => started.TrySetResult(true))
            .Returns(completion.Task);
        var repository = new NoSQLRepository<Document>(collection.Object);
        var deleting = repository.DeleteByIdAsync("507f1f77bcf86cd799439011");
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Task.WhenAny(deleting, Task.Delay(200));
            Assert.False(deleting.IsCompleted);
            completion.SetException(new InvalidOperationException("Driver failed"));
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => deleting);
            Assert.Equal("Driver failed", exception.Message);
        }
        finally { completion.TrySetResult(new Document()); }
    }

    [Fact]
    public void Controller_helpers_load_against_the_current_ASPNET_framework()
    {
        var result = Assert.IsType<OkObjectResult>(new TestController().Respond());
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Value);
    }

    [Fact]
    public void SqlServer_provider_translates_repository_queries_without_a_connection()
    {
        using var context = new TestContext(new DbContextOptionsBuilder<TestContext>()
            .UseSqlServer("Server=localhost;Database=Compatibility;Integrated Security=true;TrustServerCertificate=true")
            .Options);
        var repository = new EFCoreUnitOfWorkManager<TestContext>(context).Repository<Product>();
        var query = repository.FindAllInclude(p => p.Quantity > 0, p => p.Category).ToQueryString();
        Assert.Contains("SELECT", query);
        Assert.Contains("LEFT JOIN", query);
        Assert.Contains("[Quantity] > 0", query);
    }
    [Fact]
    public async Task Async_save_unwraps_SQL_Server_errors_without_losing_the_provider_stack()
    {
        // SqlException has no public constructor. This test uses only exception identity and stack.
        var sqlException = (SqlException)RuntimeHelpers.GetUninitializedObject(typeof(SqlException));
        try { throw sqlException; }
        catch (SqlException) { }
        var originalStack = sqlException.StackTrace;
        var context = new Mock<DbContext>();
        context.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException("SQL Server save failed", sqlException));
        using var work = new EFCoreUnitOfWork<DbContext>(context.Object);

        var actual = await Assert.ThrowsAsync<SqlException>(() => work.SaveChangesAsync());

        Assert.Same(sqlException, actual);
        Assert.Contains(originalStack, actual.StackTrace);
    }

    [Theory]
    [InlineData("update")]
    [InlineData("concurrency")]
    [InlineData("cancellation")]
    [InlineData("unexpected")]
    public async Task Async_save_preserves_other_exception_instances(string errorKind)
    {
        Exception original = errorKind switch
        {
            "update" => new DbUpdateException("Save failed without an inner exception"),
            "concurrency" => new DbUpdateConcurrencyException("Row changed"),
            "cancellation" => new OperationCanceledException("Save cancelled"),
            _ => new InvalidOperationException("Invalid context state")
        };
        var context = new Mock<DbContext>();
        context.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(original);
        using var work = new EFCoreUnitOfWork<DbContext>(context.Object);

        var actual = await Record.ExceptionAsync(() => work.SaveChangesAsync());

        Assert.Same(original, actual);
    }
    private sealed class TestController : BaseAPIController
    {
        public IActionResult Respond() => ApiOk(new { Name = "Ready" });
    }
    public sealed class Document { public string Id { get; set; } }
    public sealed class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public int? CategoryId { get; set; }
        public Category Category { get; set; }
    }
    public sealed class Category
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
    public sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options)
    {
        public DbSet<Product> Products => Set<Product>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>().HasIndex(p => p.Name).IsUnique();
        }
    }
    private sealed class Store : IAsyncDisposable
    {
        private readonly SqliteConnection connection;
        public TestContext Context { get; }
        private Store(SqliteConnection connection, TestContext context)
        {
            this.connection = connection;
            Context = context;
        }
        public static async Task<Store> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var context = new TestContext(new DbContextOptionsBuilder<TestContext>().UseSqlite(connection).Options);
            await context.Database.EnsureCreatedAsync();
            return new Store(connection, context);
        }
        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}

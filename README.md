# Codekali.Net.Persistence

Reusable repositories for EF Core and MongoDB, a unit of work for saving EF Core changes, and helpers for ASP.NET Core responses, error handling, mapping, and access logging.

## Choose your version

One package name, with separate release lines:

| Your application | EF Core provider | Package version | Framework in the package |
| --- | --- | --- | --- |
| .NET 8 | 8.x | 8.x.x | net8.0 |
| .NET 9 | 9.x | 9.x.x | net9.0 |
| .NET 10 | 10.x | 10.x.x | net10.0 |

Use the package line matching your application's EF Core major version. Install the ASP.NET Core runtime when deploying, since the library also contains web controllers. Database providers and connections are configured by your application.

After the corresponding release is published to NuGet.org:

```powershell
# Example for a .NET 10 application using EF Core 10
dotnet add package Codekali.Net.Persistence --version 10.0.1
```

See [Install.md](https://github.com/codekali/Codekali.Net.Persistence/blob/main/Install.md) for the other versions and Visual Studio instructions.

## Basic usage

With an existing `dbContext` and a new `product` entity from your application:

```csharp
using Codekali.Net.Persistence.EFCore;

var manager = new EFCoreUnitOfWorkManager<AppDbContext>(dbContext);
var products = manager.Repository<Product>();

using var work = manager.Begin();
await products.InsertAsync(product);
await work.SaveChangesAsync();
```

Replace `AppDbContext` and `Product` with your types. `InsertAsync()` queues the change; `SaveChangesAsync()` writes it to the database. The asynchronous save detaches tracked entities after success; the synchronous save retains tracking.

For MongoDB, configure `IMongoDbSettings.ConnectionString` and `IMongoDbSettings.DatabaseName`, then use `NoSQLRepository<TDocument>` from `Codekali.Net.Persistence.EFNoSQL`. You can also pass an existing `IMongoCollection<TDocument>` to its constructor. MongoDB writes run directly against the database and are not part of an EF Core unit of work.

## Compatibility

See [Compatibility.md](https://github.com/codekali/Codekali.Net.Persistence/blob/main/Compatibility.md) for supported versions, runtime requirements, and database behavior.

## License

[Apache 2.0](https://github.com/codekali/Codekali.Net.Persistence/blob/main/LICENSE).

# Compatibility

## Choose the matching package

| Application | EF Core provider | Initial package version |
| --- | --- | --- |
| .NET 8 | 8.x | 8.0.1 |
| .NET 9 | 9.x | 9.0.1 |
| .NET 10 | 10.x | 10.0.1 |

All versions use the package name `Codekali.Net.Persistence`. Install the line matching your application's .NET and EF Core major version. Keep your EF Core database provider on the same major version.

For updates, stay within your current package line, such as `8.0.1` to a newer `8.x` release. Move to the next major line when upgrading .NET and EF Core together.

See [Install.md](Install.md) for installation commands and Visual Studio instructions.

## Runtime requirements

- Deploy with the matching ASP.NET Core runtime; this package also includes API and MVC helpers. ASP.NET Core web applications already use this framework.
- Configure the database connection and install the EF Core provider needed by your application.
- Keep the package's dependency versions compatible when adding your own direct references. The .NET 8/9 lines use SqlClient 6.1.x, while the .NET 10 line uses SqlClient 8.x.
- MongoDB support uses MongoDB.Driver 3.x. Check your server version and serialization settings when migrating from a 2.x driver.

## Database behavior

- EF Core repository inserts, updates, and deletes generally require an explicit save. `CreateOrUpdateAsync` saves its changes internally and expects an integer key.
- An asynchronous unit-of-work save clears tracked entities after success. A synchronous save retains tracking.
- MongoDB writes run directly against the database and do not participate in an EF Core unit of work.
- Provider-specific SQL and query support depend on your database provider and server.

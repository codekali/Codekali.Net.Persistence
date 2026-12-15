# Install Codekali.Net.Persistence

Choose the version matching your application's .NET and EF Core major version. These commands work after the releases are published to NuGet.org.

| .NET / EF Core | Package version |
| --- | --- |
| 8 | 8.0.1 |
| 9 | 9.0.1 |
| 10 | 10.0.1 |

## PowerShell

Open PowerShell in your project's folder and run the matching command:

```powershell
# .NET 8 / EF Core 8
dotnet add package Codekali.Net.Persistence --version 8.0.1

# .NET 9 / EF Core 9
dotnet add package Codekali.Net.Persistence --version 9.0.1

# .NET 10 / EF Core 10
dotnet add package Codekali.Net.Persistence --version 10.0.1
```

Run only the command for your application. Keep your database provider (such as Microsoft.EntityFrameworkCore.SqlServer) on the same EF Core major version.

## Visual Studio

1. Right-click your project and choose **Manage NuGet Packages**.
2. Select **nuget.org** and search for **Codekali.Net.Persistence**.
3. Choose the matching 8.x, 9.x, or 10.x version and install it.

No GitHub token or private source is needed. Remove any reference to a manually copied DLL. Deploy with the matching ASP.NET Core runtime because this package also includes web helpers.

For updates, select a newer version within the same release line. Move to the next major line when upgrading your application's .NET and EF Core versions together.

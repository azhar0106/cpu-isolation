# CPU Isolation

Building the solution requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10) on Windows. The desktop app uses WPF.

Run these commands from the repository root in PowerShell.

```powershell
Set-Location src/CpuIsolation
dotnet restore
dotnet build -c Release
dotnet test -c Release --no-build
```

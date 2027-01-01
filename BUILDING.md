# Build Tabbed Start 2.0.0.0

Use Windows x64, the .NET 8 SDK (tested with 8.0.428), Python 3.10 or later and the 64-bit .NET Framework C# compiler included with Windows. Restore the NuGet dependencies on the first build. The solution and some project directories retain their original DeckZ names.

## Build the portable application

Run these commands in PowerShell from the repository root in a fresh checkout. Use a new output directory for each portable build.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release --artifacts-path artifacts -p:Platform=x64 -p:DebugType=None -p:DebugSymbols=false
$exe = Get-ChildItem artifacts/bin/DeckZ -Filter Tabbed.Start.exe -File -Recurse
python Packaging/compact.py $exe.DirectoryName portable
./Tests/PortableLayout.ps1 -Package (Resolve-Path portable).Path
```

Keep the top-level `portable/Tabbed.Start.exe` alongside the entire `portable/app` directory. Use the top-level executable when linking Side Taskbar.

## Run the tests

```powershell
dotnet run --project Tests/DeckZ.Tests.csproj -c Release -p:Platform=x64
```

The test project uses separate fixtures. The portable application uses the current Windows user's profile.

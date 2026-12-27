<p align="center">
   <img width="450" src="../assets/LogoWithText.svg" alt="Rappd logo">
</p>
<h1 align="center">Rapid Application Development Framework</h1>
<p align="center">Speed up your C# software development.</p>

## Visual Studio

The repository uses the newer XML-based `.slnx` solution format, supported by current versions of Visual Studio and the .NET CLI.

To list projects in the solution, run:

```bash
dotnet sln Rappd.slnx list
```

To migrate an existing `.sln` file to `.slnx`, run:

```bash
dotnet sln Rappd.sln migrate
```

The migration creates an `.slnx` file alongside the existing solution. Keep the `.sln` file if older Visual Studio versions or build tools in your workflow still require it; update scripts and CI to reference the `.slnx` file when switching.
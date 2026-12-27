param(
    [Parameter(Mandatory)]
    [string] $PackageDirectory,

    [string] $ProjectName = 'Demo.Generators',
    [string] $ExpectedNamespace = 'Demo.Generators'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$sdkPackage = @(Get-ChildItem -LiteralPath $PackageDirectory -Filter 'Keboo.SourceWeaver.Sdk.*.nupkg' -File)
$templatePackage = @(Get-ChildItem -LiteralPath $PackageDirectory -Filter 'Keboo.SourceWeaver.Templates.*.nupkg' -File)
if ($sdkPackage.Count -ne 1 -or $templatePackage.Count -ne 1) {
    throw 'Expected exactly one SDK package and one template package.'
}

$scratch = Join-Path ([System.IO.Path]::GetTempPath()) "sourceweaver-template-$([guid]::NewGuid())"
New-Item -ItemType Directory -Path $scratch | Out-Null

Push-Location $scratch
try {
    New-Item -ItemType Directory -Path feed, Consumer | Out-Null
    Copy-Item -LiteralPath $sdkPackage[0].FullName -Destination feed
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../../global.json') -Destination .
    @'
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Keboo.SourceWeaver.Sdk" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
'@ | Set-Content -LiteralPath NuGet.Config

    $templateHive = Join-Path $scratch .template-hive
    dotnet new install $templatePackage[0].FullName --debug:custom-hive $templateHive
    dotnet new keboo.sourceweaver --name $ProjectName --debug:custom-hive $templateHive

    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../$ProjectName/$ProjectName.csproj"
                      OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
    <AdditionalFiles Include="Greeting.txt" />
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath Consumer/Consumer.csproj
    "System.Console.WriteLine($ExpectedNamespace.Generated.Greeting.Message);" | Set-Content -LiteralPath Consumer/Program.cs
    $greeting = 'Hello, "SourceWeaver"!'
    $greeting | Set-Content -LiteralPath Consumer/Greeting.txt

    dotnet restore Consumer/Consumer.csproj --packages (Join-Path $scratch packages)
    dotnet build Consumer/Consumer.csproj --configuration Release --no-restore
    $output = dotnet run --project Consumer/Consumer.csproj --configuration Release --no-build
    if ($output -ne $greeting) {
        throw "Expected the generator to emit '$greeting', but the consumer printed '$output'."
    }
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $scratch -Recurse -Force
}

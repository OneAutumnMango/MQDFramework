---
title: Install the template from NuGet
---

# Install the template from NuGet

Install the `MQDTemplate` project template as the NuGet package `MQDModding.MQDTemplate`, update it, remove it, or fall back to installing it from a clone of the template repository.

The package is published by the template repository's `publish.yml` workflow when a version tag is pushed. As of this page the package has not been published and the workflow has not run on GitHub (see [Status and known issues](../reference/status-and-known-issues.md)), so the commands below work once the first version is on nuget.org. Until then, use [the clone fallback](#install-from-a-clone).

## Prerequisites

- The .NET SDK 9.0 or later (`dotnet --version` prints the version).
- Internet access to nuget.org.

## Install the latest version

```powershell
dotnet new install MQDModding.MQDTemplate
```

Check: the output lists `MQDFramework Mod` with the short name `mqd-mod`, and `dotnet new list mqd-mod` shows exactly one row.

The template version is independent of the framework version. The framework version a scaffold uses is set by `MQDFrameworkVersion` in the scaffold's `.csproj`, not by the template package version.

## Install a specific version

```powershell
dotnet new install MQDModding.MQDTemplate::<version>
```

Replace `<version>` with a published version, for example `0.1.0`. A version with a suffix, such as `1.0.0-rc1`, is a prerelease: name it explicitly like this to install it.

## Update

Run the install command again. It installs the latest version in place of the installed one:

```powershell
dotnet new install MQDModding.MQDTemplate
```

Scaffolds you already made are not changed. They keep the files they were created with.

## Uninstall

```powershell
dotnet new uninstall MQDModding.MQDTemplate
```

`dotnet new uninstall` without an argument lists every installed template and the command that removes each one.

## Fix a short-name clash

Only one installed template may use the short name `mqd-mod`. If an older copy of the template is installed, for example from a clone of the template repository, `dotnet new mqd-mod` fails with `Unable to resolve the template, the following installed templates are conflicting` and exit code 103. Run `dotnet new list mqd-mod`: it must show one row. If it shows two, uninstall the one you do not want. A copy installed from a folder is removed with `dotnet new uninstall <path of that folder>`; a copy installed from the package is removed with the command in the previous section. `dotnet new` cannot choose between two templates that share a short name.

## Install from a clone

This works without the package. `dotnet new` cannot install straight from a Git URL, so clone the repository and install the folder:

```powershell
git clone https://github.com/OneAutumnMango/MQDTemplate.git
dotnet new install .\MQDTemplate
```

Keep the clone where it is: `dotnet new` reads the template from that folder. To update, run `git pull` and the install command again. To uninstall, run `dotnet new uninstall` followed by the path of the clone.

## Make a mod

With the template installed, follow [Make a mod from the template](../tutorials/mod-from-template.md#2-create-the-mod). The scaffold parameters and the files the template generates are listed in [Mod template reference](../reference/mod-template.md).

## For the template's maintainers

The template is released separately from the framework, after it: release the framework first (see [Release a new version](release.md)), then bump the framework pin in the template and push a tag of the form `X.Y.Z` (no `v` prefix) to the template repository. The tag is the package version. The steps, the behaviour of `publish.yml` and the one-time trusted publishing setup (the nuget.org policy, the `NUGET_USER` secret and the `nuget` environment) are in the "Releasing the template" section of the template repository's [CONTRIBUTING.md](https://github.com/OneAutumnMango/MQDTemplate/blob/main/CONTRIBUTING.md#releasing-the-template). The setup mirrors the framework's, which is described under Prerequisites in [Release a new version](release.md), with the repository `MQDTemplate` and the workflow file `publish.yml`. The scaffold's own `Release` workflow also starts on a template tag and is expected to fail at its tag check; see step 10 of [Release a new version](release.md).
